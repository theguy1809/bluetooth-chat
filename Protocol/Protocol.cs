using System;
using System.IO;
using System.Text;
using Newtonsoft.Json;

namespace BluetoothChat
{
    /// <summary>Frame construction and JSON codec. Headers are always exactly one line.</summary>
    public static class Protocol
    {
        public const string PublicScope = "PUBLIC";
        public const string PrivateScope = "PRIVATE";
        public const string TargetPublic = "PUBLIC";

        public const string TypeText = "TEXT";
        public const string TypeFile = "FILE";
        public const string TypeHistory = "HISTORY";
        public const string TypeHello = "HELLO";
        public const string TypeNick = "NICK";
        public const string TypePing = "PING";
        public const string TypePong = "PONG";

        private static readonly JsonSerializerSettings SerializerSettings = new JsonSerializerSettings
        {
            Formatting = Formatting.None,
            NullValueHandling = NullValueHandling.Ignore,
            MissingMemberHandling = MissingMemberHandling.Ignore,
            DateParseHandling = DateParseHandling.None
        };

        public static long NowUnixMs()
        {
            return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        }

        public static string NewMessageId()
        {
            return Guid.NewGuid().ToString("N");
        }

        public static byte[] Encode(Frame frame)
        {
            string json = JsonConvert.SerializeObject(frame, SerializerSettings);
            if (json.IndexOf('\n') >= 0 || json.IndexOf('\r') >= 0)
                throw new InvalidOperationException("A frame header must not contain line breaks.");
            return Encoding.UTF8.GetBytes(json + "\n");
        }

        public static Frame Parse(string json)
        {
            Frame frame = JsonConvert.DeserializeObject<Frame>(json, SerializerSettings);
            if (frame == null || string.IsNullOrWhiteSpace(frame.PayloadType))
                throw new InvalidDataException("Malformed frame: missing payloadType.");
            frame.PayloadType = frame.PayloadType.Trim().ToUpperInvariant();
            return frame;
        }

        public static Frame Hello(string senderId, string nickname)
        {
            return new Frame
            {
                MessageId = NewMessageId(),
                PayloadType = TypeHello,
                SenderId = senderId,
                SenderNickname = nickname,
                TimestampUtc = NowUnixMs()
            };
        }

        public static Frame Nick(string senderId, string nickname)
        {
            return new Frame
            {
                MessageId = NewMessageId(),
                PayloadType = TypeNick,
                SenderId = senderId,
                SenderNickname = nickname,
                TimestampUtc = NowUnixMs()
            };
        }

        public static Frame Ping(string senderId, string nickname)
        {
            return new Frame
            {
                MessageId = NewMessageId(),
                PayloadType = TypePing,
                SenderId = senderId,
                SenderNickname = nickname,
                TimestampUtc = NowUnixMs()
            };
        }

        public static Frame Pong(string senderId, string nickname)
        {
            return new Frame
            {
                MessageId = NewMessageId(),
                PayloadType = TypePong,
                SenderId = senderId,
                SenderNickname = nickname,
                TimestampUtc = NowUnixMs()
            };
        }

        public static Frame Text(string senderId, string nickname, string scope, string targetId, string text)
        {
            return new Frame
            {
                MessageId = NewMessageId(),
                PayloadType = TypeText,
                Scope = scope,
                SenderId = senderId,
                SenderNickname = nickname,
                TargetId = targetId,
                TimestampUtc = NowUnixMs(),
                Text = text
            };
        }

        public static Frame History(string senderId, string nickname, string messageId, long timestampUtc, string text)
        {
            return new Frame
            {
                MessageId = messageId,
                PayloadType = TypeHistory,
                Scope = PublicScope,
                SenderId = senderId,
                SenderNickname = nickname,
                TargetId = TargetPublic,
                TimestampUtc = timestampUtc,
                Text = text
            };
        }

        public static Frame File(string senderId, string nickname, string scope, string targetId, string fileName, long fileSize)
        {
            return new Frame
            {
                MessageId = NewMessageId(),
                PayloadType = TypeFile,
                Scope = scope,
                SenderId = senderId,
                SenderNickname = nickname,
                TargetId = targetId,
                TimestampUtc = NowUnixMs(),
                FileName = fileName,
                FileSize = fileSize
            };
        }
    }
}
