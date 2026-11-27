using System;
using System.Runtime.InteropServices;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The calls into OpenAL Soft that the mod binds by name (round 100). Only functions
    /// the library offers by name stand here; <c>NativeLibraryTests</c> checks each one
    /// against the file's export table. Newer calls (the scheduled start, reopening a
    /// device, the calls that name their context) are not offered by name in 1.25.2 and
    /// are reached through <c>alGetProcAddress</c> when they are needed.
    ///
    /// The values are copied from the library's own headers at version 1.25.2 (al.h,
    /// alc.h, alext.h).
    /// </summary>
    internal static class OpenAlNative
    {
        /// <summary>
        /// The library's file name: OpenAL Soft's soft_oal.dll under a name of the mod's
        /// own, so it cannot be mistaken for another copy of OpenAL in the game's process
        /// (a library is found by its bare file name). See libs/openal/README.md.
        /// </summary>
        public const string Library = "BannerlordAccess.OpenALSoft.dll";

        // ---- values: the core interface ------------------------------------------------------
        public const int AL_NONE = 0;
        public const int AL_TRUE = 1;
        public const int AL_SOURCE_RELATIVE = 0x202;
        public const int AL_LOOPING = 0x1007;
        public const int AL_POSITION = 0x1004;
        public const int AL_BUFFER = 0x1009;
        public const int AL_GAIN = 0x100A;
        public const int AL_SOURCE_STATE = 0x1010;
        public const int AL_PLAYING = 0x1012;
        public const int AL_FORMAT_MONO16 = 0x1101;
        public const int AL_VERSION = 0xB002;
        public const int AL_NO_ERROR = 0;

        public const int ALC_FREQUENCY = 0x1007;
        public const int ALC_REFRESH = 0x1008;
        public const int ALC_MONO_SOURCES = 0x1010;
        public const int ALC_ALL_DEVICES_SPECIFIER = 0x1013;

        // ---- values: extensions -----------------------------------------------------------------
        public const int ALC_FORMAT_CHANNELS_SOFT = 0x1990;
        public const int ALC_FORMAT_TYPE_SOFT = 0x1991;
        public const int ALC_HRTF_SOFT = 0x1992;
        public const int ALC_HRTF_STATUS_SOFT = 0x1993;
        public const int ALC_NUM_HRTF_SPECIFIERS_SOFT = 0x1994;
        public const int ALC_HRTF_SPECIFIER_SOFT = 0x1995;
        public const int ALC_HRTF_ID_SOFT = 0x1996;
        public const int ALC_OUTPUT_LIMITER_SOFT = 0x199A;
        public const int ALC_OUTPUT_MODE_SOFT = 0x19AC;

        public const int ALC_FLOAT_SOFT = 0x1406;
        public const int ALC_MONO_SOFT = 0x1500;
        public const int ALC_STEREO_SOFT = 0x1501;
        public const int ALC_QUAD_SOFT = 0x1503;
        public const int ALC_SURROUND_5_1_SOFT = 0x1504;
        public const int ALC_SURROUND_6_1_SOFT = 0x1505;
        public const int ALC_SURROUND_7_1_SOFT = 0x1506;
        public const int ALC_STEREO_BASIC_SOFT = 0x19AE;
        public const int ALC_STEREO_UHJ_SOFT = 0x19AF;
        public const int ALC_STEREO_HRTF_SOFT = 0x19B2;

        // Rendering into memory in a format that keeps every direction apart: first-order
        // ambisonics, four channels. With the ACN layout they are W (everything), Y (to
        // the left), Z (up) and X (ahead).
        public const int ALC_BFORMAT3D_SOFT = 0x1507;
        public const int ALC_AMBISONIC_LAYOUT_SOFT = 0x1997;
        public const int ALC_AMBISONIC_SCALING_SOFT = 0x1998;
        public const int ALC_AMBISONIC_ORDER_SOFT = 0x1999;
        public const int ALC_ACN_SOFT = 1;
        public const int ALC_SN3D_SOFT = 1;

        public const int ALC_HRTF_DISABLED_SOFT = 0;
        public const int ALC_HRTF_ENABLED_SOFT = 1;
        public const int ALC_HRTF_DENIED_SOFT = 2;
        public const int ALC_HRTF_REQUIRED_SOFT = 3;
        public const int ALC_HRTF_HEADPHONES_DETECTED_SOFT = 4;
        public const int ALC_HRTF_UNSUPPORTED_FORMAT_SOFT = 5;

        // ---- the device and its context -----------------------------------------------------------
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr alcOpenDevice(IntPtr deviceName);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr alcLoopbackOpenDeviceSOFT(IntPtr deviceName);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool alcCloseDevice(IntPtr device);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr alcCreateContext(IntPtr device, int[] attributes);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void alcDestroyContext(IntPtr context);

        /// <summary>
        /// Makes a context the calling thread's own. The mod never uses the process-wide
        /// current context: the game's thread, a timer's thread and test threads all call in.
        /// </summary>
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool alcSetThreadContext(IntPtr context);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int alcGetError(IntPtr device);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void alcGetIntegerv(IntPtr device, int parameter, int size, int[] values);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr alcGetString(IntPtr device, int parameter);

        /// <summary>One text of a numbered list the device has: the names of the ear data it found.</summary>
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr alcGetStringiSOFT(IntPtr device, int parameter, int index);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void alcDevicePauseSOFT(IntPtr device);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void alcDeviceResumeSOFT(IntPtr device);

        /// <summary>Renders the next frames of a device that renders into memory.</summary>
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void alcRenderSamplesSOFT(IntPtr device, [Out] float[] buffer, int frames);

        // ---- sounds and voices ----------------------------------------------------------------------
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void alGenBuffers(int count, [Out] uint[] buffers);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void alDeleteBuffers(int count, uint[] buffers);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void alBufferData(uint buffer, int format, short[] data, int sizeInBytes, int sampleRate);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void alGenSources(int count, [Out] uint[] sources);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void alDeleteSources(int count, uint[] sources);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void alSourcei(uint source, int parameter, int value);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void alSourcef(uint source, int parameter, float value);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void alSource3f(uint source, int parameter, float x, float y, float z);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void alGetSourcei(uint source, int parameter, out int value);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void alSourcePlay(uint source);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void alSourceStop(uint source);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void alDistanceModel(int model);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int alGetError();

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr alGetString(int parameter);
    }
}
