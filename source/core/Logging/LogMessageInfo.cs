//
// Copyright (C) 2026 kagikn & contributors
// License: https://github.com/scripthookvdotnet/scripthookvdotnet#license
//

namespace SHVDN
{
    internal struct LogMessageInfo
    {
        public LogMessageInfo(Log.Level level, string[] message)
            : this(level, default(Log.Options), message)
        {
        }

        public LogMessageInfo(Log.Level level, Log.Options opt, string[] message)
        {
            Level = level;
            Options = opt;
            Message = message;
        }

        public Log.Level Level { get; set; }

        public Log.Options Options { get; set; }

        public string[] Message { get; set; }
    }
}
