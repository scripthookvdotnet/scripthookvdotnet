//
// Copyright (C) 2015 crosire & kagikn & contributors
// License: https://github.com/scripthookvdotnet/scripthookvdotnet#license
//

using System;
using System.Collections.Generic;
using System.IO;

namespace SHVDN
{
    public static class Log
    {
        public enum Level
        {
            Error,
            Warning,
            Info,
            Debug,
        }

        public readonly struct Options
        {
            /// <summary>
            /// Gets or initiates a value that indicates whether the log should be written to the console.
            /// </summary>
            public bool SuppressLogToConsole { get; init; }

            /// <summary>
            /// Gets or initiates a value that indicates whether the log should be written to the log file.
            /// </summary>
            public bool SuppressLogToFile { get; init; }
        }

        private static string FilePath => Path.ChangeExtension(typeof(ScriptDomain).Assembly.Location, ".log");

        internal static string FileName => Path.GetFileName(FilePath);

        private static List<LogMessageInfo> s_pendingConsoleMessages = new();

        public static void Init()
        {
            string versionStr = "v" + typeof(ScriptHookVDotNet).Assembly.GetName().Version.ToString(4 /*  major.minor.build.revision */ );

#if DEBUG
            versionStr = "Developer Build";
#endif

            try
            {
                File.WriteAllText(FilePath, $"--- Community Script Hook V .NET {versionStr} ---" + Environment.NewLine);
            }
            catch
            {
                // Ignore exceptions
            }
        }

        public static void Message(Level level, params string[] message)
        {
            WriteToFile(level, message);
            WriteToConsole(level, message);
        }

        public static void Message(Level level, Options opt, params string[] message)
        {
            if (!opt.SuppressLogToFile)
            {
                WriteToFile(level, message);
            }

            if (!opt.SuppressLogToConsole)
            {
                WriteToConsole(level, message);
            }
        }

        /// <summary>
        /// Signals that a new instance of <see cref="Console"/> was created.
        /// </summary>
        /// <remarks>
        /// The <paramref name="sender"/> must be a <see cref="Console"/> instance; otherwise it will be ignored.
        /// </remarks>
        /// <param name="sender">The console instance that was created.</param>
        internal static void SignalConsoleCreation(object sender)
        {
            if (sender is not Console console)
            {
                return;
            }

            foreach (LogMessageInfo pendingMsg in s_pendingConsoleMessages)
            {
                console.Print(pendingMsg.Level, pendingMsg.Message);
            }

            s_pendingConsoleMessages.Clear();
        }

        private static void WriteToFile(Level level, params string[] message)
        {
            try
            {
                using (var fs = new FileStream(FilePath, FileMode.Append, FileAccess.Write, FileShare.Read))
                {
                    using (var sw = new StreamWriter(fs))
                    {
                        sw.Write(string.Concat("[", DateTime.Now.ToString("HH:mm:ss"), "] "));

                        switch (level)
                        {
                            case Level.Info:
                                sw.Write("[INFO] ");
                                break;
                            case Level.Error:
                                sw.Write("[ERROR] ");
                                break;
                            case Level.Warning:
                                sw.Write("[WARNING] ");
                                break;
                            case Level.Debug:
                                sw.Write("[DEBUG] ");
                                break;
                        }

                        foreach (string str in message)
                        {
                            sw.Write(str);
                        }

                        sw.WriteLine();
                    }
                }
            }
            catch (Exception ex)
            {
                WriteToConsole(Level.Error, "Failed to write to log file: ", ex.ToString());
            }
        }

        private static void WriteToConsole(Level level, params string[] message)
        {
            var console = AppDomain.CurrentDomain.GetData("Console") as Console;

            if (level == Level.Debug || level == Level.Info)
            {
                return;
            }

            if (console == null)
            {
                s_pendingConsoleMessages.Add(new LogMessageInfo(level, string.Concat(message)));
                return;
            }

            console.Print(level, string.Join(string.Empty, message));
        }
    }
}
