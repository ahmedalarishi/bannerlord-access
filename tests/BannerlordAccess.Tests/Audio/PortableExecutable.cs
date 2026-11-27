using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// Reads from a Windows library file what the tests need to know about it without
    /// loading it: which processor it is for, which other libraries it needs, and which
    /// functions it offers by name.
    /// </summary>
    internal sealed class PortableExecutable
    {
        private readonly byte[] _data;
        private readonly List<(uint VirtualAddress, uint Size, uint RawAddress)> _sections = new List<(uint, uint, uint)>();
        private readonly int _directories;

        public PortableExecutable(string path)
        {
            _data = File.ReadAllBytes(path);
            int header = BitConverter.ToInt32(_data, 0x3C);
            if (_data[header] != 'P' || _data[header + 1] != 'E')
            {
                throw new InvalidDataException(path + " is not a Windows program file.");
            }

            Machine = BitConverter.ToUInt16(_data, header + 4);
            int sectionCount = BitConverter.ToUInt16(_data, header + 6);
            int optionalSize = BitConverter.ToUInt16(_data, header + 20);
            int optional = header + 24;
            Is64BitFormat = BitConverter.ToUInt16(_data, optional) == 0x20B;
            _directories = optional + (Is64BitFormat ? 112 : 96);
            int sectionTable = optional + optionalSize;
            for (int i = 0; i < sectionCount; i++)
            {
                int entry = sectionTable + 40 * i;
                uint virtualSize = BitConverter.ToUInt32(_data, entry + 8);
                uint virtualAddress = BitConverter.ToUInt32(_data, entry + 12);
                uint rawSize = BitConverter.ToUInt32(_data, entry + 16);
                uint rawAddress = BitConverter.ToUInt32(_data, entry + 20);
                _sections.Add((virtualAddress, Math.Max(virtualSize, rawSize), rawAddress));
            }
        }

        /// <summary>0x8664 is a 64-bit Intel or AMD processor.</summary>
        public ushort Machine { get; }

        public bool Is64BitFormat { get; }

        /// <summary>True when the file carries a signature block.</summary>
        public bool HasCertificateTable => BitConverter.ToUInt32(_data, _directories + 8 * 4) != 0;

        /// <summary>The libraries this one needs, as their file names.</summary>
        public IReadOnlyList<string> ImportedLibraries()
        {
            var names = new List<string>();
            uint table = BitConverter.ToUInt32(_data, _directories + 8 * 1);
            if (table == 0)
            {
                return names;
            }

            int offset = Offset(table);
            while (true)
            {
                uint lookup = BitConverter.ToUInt32(_data, offset);
                uint name = BitConverter.ToUInt32(_data, offset + 12);
                uint thunk = BitConverter.ToUInt32(_data, offset + 16);
                if (lookup == 0 && name == 0 && thunk == 0)
                {
                    return names;
                }

                names.Add(Text(Offset(name)));
                offset += 20;
            }
        }

        /// <summary>The functions this library offers by name.</summary>
        public ISet<string> ExportedNames()
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            uint table = BitConverter.ToUInt32(_data, _directories);
            if (table == 0)
            {
                return names;
            }

            int export = Offset(table);
            int count = BitConverter.ToInt32(_data, export + 24);
            int nameTable = Offset(BitConverter.ToUInt32(_data, export + 32));
            for (int i = 0; i < count; i++)
            {
                names.Add(Text(Offset(BitConverter.ToUInt32(_data, nameTable + 4 * i))));
            }

            return names;
        }

        private int Offset(uint address)
        {
            foreach ((uint virtualAddress, uint size, uint rawAddress) in _sections)
            {
                if (address >= virtualAddress && address < virtualAddress + size)
                {
                    return (int)(address - virtualAddress + rawAddress);
                }
            }

            throw new InvalidDataException("An address in the file's tables points outside its sections.");
        }

        private string Text(int offset)
        {
            int end = Array.IndexOf(_data, (byte)0, offset);
            return Encoding.ASCII.GetString(_data, offset, end - offset);
        }
    }
}
