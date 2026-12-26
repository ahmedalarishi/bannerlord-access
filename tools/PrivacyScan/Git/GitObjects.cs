using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace BannerlordAccess.PrivacyScan.Git
{
    /// <summary>One line of a folder as git stores it: what kind of thing, its name, its object.</summary>
    public sealed class TreeEntry
    {
        public TreeEntry(string mode, byte[] nameBytes, string id)
        {
            Mode = mode;
            NameBytes = nameBytes;
            Id = id;
        }

        /// <summary>"100644" a file, "100755" a program, "40000" a folder, "120000" a link, "160000" another repository.</summary>
        public string Mode { get; }

        /// <summary>The name exactly as stored, so writing it back changes nothing.</summary>
        public byte[] NameBytes { get; }

        public string Name => Encoding.UTF8.GetString(NameBytes);

        public string Id { get; }

        public bool IsFolder => Mode == "40000";

        /// <summary>Whether its object is a file version: another repository's commit is not held here.</summary>
        public bool IsFile => !IsFolder && Mode != "160000";
    }

    /// <summary>A commit or a tag as stored: its header lines and its message, as bytes.</summary>
    public sealed class StoredCommit
    {
        public StoredCommit(List<string> headers, byte[] message)
        {
            Headers = headers;
            Message = message;
        }

        /// <summary>"tree ...", "parent ...", "author ...", "committer ...", and whatever else the commit carries.</summary>
        public List<string> Headers { get; }

        public byte[] Message { get; }
    }

    /// <summary>
    /// Git's stored forms, read and written directly: a folder (tree), a commit, and a
    /// loose object file. Writing through these and not through a command per object is
    /// what lets a rewrite of the whole history run in seconds, and it changes nothing a
    /// plain copy would not: an object's id is the SHA-1 of its kind, size and content,
    /// so identical content always lands on the identical id. "git fsck" checks the result.
    /// Repositories that use SHA-256 ids are not supported.
    /// </summary>
    public static class GitObjects
    {
        private const int IdBytes = 20;

        /// <summary>The entries of a folder: "mode name", a zero byte, then twenty id bytes, again and again.</summary>
        public static List<TreeEntry> ParseTree(byte[] content)
        {
            var entries = new List<TreeEntry>();
            int position = 0;
            while (position < content.Length)
            {
                int space = Array.IndexOf(content, (byte)' ', position);
                int zero = space < 0 ? -1 : Array.IndexOf(content, (byte)0, space);
                // The id's last byte sits IdBytes after the zero byte; it must be inside the content.
                if (space < 0 || zero < 0 || zero + IdBytes >= content.Length)
                {
                    throw new GitException("A stored folder is not in the form this scan reads.");
                }

                string mode = Encoding.ASCII.GetString(content, position, space - position);
                var name = new byte[zero - space - 1];
                Array.Copy(content, space + 1, name, 0, name.Length);
                var id = new StringBuilder(IdBytes * 2);
                for (int i = 1; i <= IdBytes; i++)
                {
                    id.Append(content[zero + i].ToString("x2"));
                }

                entries.Add(new TreeEntry(mode, name, id.ToString()));
                position = zero + IdBytes + 1;
            }

            return entries;
        }

        public static byte[] SerializeTree(IEnumerable<TreeEntry> entries)
        {
            using (var stream = new MemoryStream())
            {
                foreach (TreeEntry entry in entries)
                {
                    byte[] mode = Encoding.ASCII.GetBytes(entry.Mode + " ");
                    stream.Write(mode, 0, mode.Length);
                    stream.Write(entry.NameBytes, 0, entry.NameBytes.Length);
                    stream.WriteByte(0);
                    for (int i = 0; i < IdBytes; i++)
                    {
                        stream.WriteByte(Convert.ToByte(entry.Id.Substring(i * 2, 2), 16));
                    }
                }

                return stream.ToArray();
            }
        }

        /// <summary>The header lines up to the first empty line, and everything after it.</summary>
        public static StoredCommit ParseCommit(byte[] content)
        {
            int split = -1;
            for (int i = 0; i + 1 < content.Length; i++)
            {
                if (content[i] == '\n' && content[i + 1] == '\n')
                {
                    split = i;
                    break;
                }
            }

            int headerEnd = split < 0 ? content.Length : split;
            string headerText = Encoding.UTF8.GetString(content, 0, headerEnd);
            var headers = new List<string>(headerText.Split('\n'));
            int messageStart = split < 0 ? content.Length : split + 2;
            var message = new byte[content.Length - messageStart];
            Array.Copy(content, messageStart, message, 0, message.Length);
            return new StoredCommit(headers, message);
        }

        public static byte[] SerializeCommit(StoredCommit commit)
        {
            byte[] headers = Encoding.UTF8.GetBytes(string.Join("\n", commit.Headers) + "\n\n");
            var content = new byte[headers.Length + commit.Message.Length];
            headers.CopyTo(content, 0);
            commit.Message.CopyTo(content, headers.Length);
            return content;
        }

        /// <summary>The id git gives this content: the SHA-1 of "kind size", a zero byte, and the content.</summary>
        public static string IdOf(string type, byte[] content)
        {
            using (SHA1 sha = SHA1.Create())
            {
                byte[] hash = sha.ComputeHash(WithHeader(type, content));
                var id = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash)
                {
                    id.Append(b.ToString("x2"));
                }

                return id.ToString();
            }
        }

        /// <summary>
        /// Stores the content as a loose object in the repository and returns its id. An
        /// object that is already there is left as it is.
        /// </summary>
        public static string Write(string gitFolder, string type, byte[] content)
        {
            string id = IdOf(type, content);
            string folder = Path.Combine(gitFolder, "objects", id.Substring(0, 2));
            string file = Path.Combine(folder, id.Substring(2));
            if (File.Exists(file))
            {
                return id;
            }

            Directory.CreateDirectory(folder);
            byte[] raw = WithHeader(type, content);
            string temporary = file + ".tmp";
            using (FileStream stream = File.Create(temporary))
            {
                // zlib: two header bytes, the deflated data, and the Adler-32 sum of the plain data.
                stream.WriteByte(0x78);
                stream.WriteByte(0x9C);
                using (var deflate = new DeflateStream(stream, CompressionLevel.Optimal, leaveOpen: true))
                {
                    deflate.Write(raw, 0, raw.Length);
                }

                uint sum = Adler32(raw);
                stream.WriteByte((byte)(sum >> 24));
                stream.WriteByte((byte)(sum >> 16));
                stream.WriteByte((byte)(sum >> 8));
                stream.WriteByte((byte)sum);
            }

            File.Move(temporary, file);
            return id;
        }

        private static byte[] WithHeader(string type, byte[] content)
        {
            byte[] header = Encoding.ASCII.GetBytes(type + " " + content.Length + "\0");
            var raw = new byte[header.Length + content.Length];
            header.CopyTo(raw, 0);
            content.CopyTo(raw, header.Length);
            return raw;
        }

        private static uint Adler32(byte[] data)
        {
            const uint Modulus = 65521;
            uint a = 1;
            uint b = 0;
            foreach (byte value in data)
            {
                a = (a + value) % Modulus;
                b = (b + a) % Modulus;
            }

            return (b << 16) | a;
        }
    }
}
