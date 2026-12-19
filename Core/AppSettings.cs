using System;
using System.IO;

namespace BluetoothChat
{
    /// <summary>Single place for tunable protocol / transfer limits.</summary>
    internal static class AppSettings
    {
        public const int MaxPeers = 8;
        public const long MaxFileBytes = 10L * 1024 * 1024;   // 10 MB
        public const int FileChunkSize = 32 * 1024;           // 32 KB
        public const int MaxHeaderBytes = 8 * 1024;           // one JSON line

        public const int PingIntervalSeconds = 15;
        public const int PeerTimeoutSeconds = 45;
        public const int MaintenanceIntervalMs = 5000;
        public const int ConnectTimeoutMs = 20000;

        public const int DedupCacheSize = 1000;
        public static readonly TimeSpan DedupTtl = TimeSpan.FromMinutes(10);

        /// <summary>How many recent public text lines are replayed to a newly connected peer.</summary>
        public const int HistoryReplayCount = 30;

        /// <summary>Public FILE frames are relayed in the mesh. Disable to save radio bandwidth.</summary>
        public const bool RelayPublicFiles = true;

        public static string AppDataDir { get; } =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BluetoothChat");

        public static string ReceivedFilesDir { get; } = Path.Combine(AppDataDir, "ReceivedFiles");

        public static void EnsureFolders()
        {
            Directory.CreateDirectory(AppDataDir);
            Directory.CreateDirectory(ReceivedFilesDir);
        }
    }
}
