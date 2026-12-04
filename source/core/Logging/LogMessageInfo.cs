//
// Copyright (C) 2026 kagikn & contributors
// License: https://github.com/scripthookvdotnet/scripthookvdotnet#license
//

using System;

namespace SHVDN
{
    /// <summary>
    /// Represents information about a log.
    /// </summary>
    internal readonly struct LogMessageInfo
    {
        /// <summary>
        /// Initializes a new instance of <see cref="LogMessageInfo"/>.
        /// </summary>
        /// <param name="level">The log severity.</param>
        /// <param name="message">The message.</param>
        public LogMessageInfo(Log.Level level, string[] message)
            : this(level, default(Log.Options), message)
        {
        }

        /// <summary>
        /// Initializes a new instance of <see cref="LogMessageInfo"/> using optional <see cref="Log.Options"/>.
        /// </summary>
        /// <param name="level">The log severity.</param>
        /// <param name="opt">The options.</param>
        /// <param name="message">The message.</param>
        public LogMessageInfo(Log.Level level, Log.Options opt, string[] message)
        {
            Level = level;
            Options = opt;
            Message = message;
        }

        /// <summary>
        /// Gets the log severity of this <see cref="LogMessageInfo"/>.
        /// </summary>
        public Log.Level Level { get; }

        /// <summary>
        /// Gets the optional log options of this <see cref="LogMessageInfo"/>.
        /// </summary>
        public Log.Options Options { get; }

        /// <summary>
        /// Gets the log message this <see cref="LogMessageInfo"/> represents.
        /// </summary>
        public string[] Message { get; }
    }
}
