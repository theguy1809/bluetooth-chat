using System;
using Newtonsoft.Json;

namespace BluetoothChat
{
    /// <summary>
    /// One protocol frame. The wire format is a single UTF-8 JSON line terminated by '\n'.
    /// For payloadType == "FILE", exactly <see cref="FileSize"/> raw bytes follow the header.
    /// </summary>
    public sealed class Frame
    {
        [JsonProperty("messageId")]
        public string MessageId { get; set; }

        /// <summary>TEXT, FILE, HELLO, NICK, PING, PONG.</summary>
        [JsonProperty("payloadType")]
        public string PayloadType { get; set; }

        /// <summary>PUBLIC or PRIVATE (data frames only).</summary>
        [JsonProperty("scope")]
        public string Scope { get; set; }

        [JsonProperty("senderId")]
        public string SenderId { get; set; }

        [JsonProperty("senderNickname")]
        public string SenderNickname { get; set; }

        /// <summary>"PUBLIC" or the target peer id (normalized MAC).</summary>
        [JsonProperty("targetId")]
        public string TargetId { get; set; }

        /// <summary>Unix time in milliseconds.</summary>
        [JsonProperty("timestampUtc")]
        public long TimestampUtc { get; set; }

        [JsonProperty("text")]
        public string Text { get; set; }

        [JsonProperty("fileName")]
        public string FileName { get; set; }

        [JsonProperty("fileSize")]
        public long FileSize { get; set; }
    }
}
