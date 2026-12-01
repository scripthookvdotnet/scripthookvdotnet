//
// Copyright (C) 2015 crosire & kagikn & contributors
// License: https://github.com/scripthookvdotnet/scripthookvdotnet#license
//

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace SHVDN
{
    /// <summary>
    /// Represents the default logger of SHVDN, messages will be dispatched to both the console and the log file.
    /// </summary>
    public static class Log
    {
        /// <summary>
        /// Indicates the severity of a log.
        /// </summary>
        public enum Level
        {
            Error,
            Warning,
            Info,
            Debug,
        }

        /// <summary>
        /// Represents options for a log.
        /// </summary>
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

        private static readonly ConcurrentQueue<LogMessageInfo> s_pendingMessageQueue = new();

        private static List<LogMessageInfo> s_pendingConsoleMessages = new();

        private static Thread s_dedicatedThread;

        private static readonly AutoResetEvent s_threadSignal = new(false);

        /// <summary>
        /// Gest the file path of the log file.
        /// </summary>
        private static string FilePath => Path.ChangeExtension(typeof(ScriptDomain).Assembly.Location, ".log");

        /// <summary>
        /// Gets the file name of the log file.
        /// </summary>
        internal static string FileName => Path.GetFileName(FilePath);

        /// <summary>
        /// Initializes the logger.
        /// </summary>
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

            s_dedicatedThread = new(Thread_Main) { IsBackground = true };
            s_dedicatedThread.Start();
        }

        /// <summary>
        /// Sends a message to the log file and the console.
        /// </summary>
        /// <param name="level">The severity.</param>
        /// <param name="message">The message</param>
        public static void Message(Level level, params string[] message)
            => Message(level, default(Options), message);

        /// <summary>
        /// Sends a message to the log file and the console.
        /// </summary>
        /// <param name="level">The severity.</param>
        /// <param name="opt">The options.</param>
        /// <param name="message">The message</param>
        public static void Message(Level level, Options opt, params string[] message)
        {
            s_pendingMessageQueue.Enqueue(new LogMessageInfo(level, opt, message));

            Notify();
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
                console.Print(pendingMsg.Level, string.Concat(pendingMsg.Message));
            }

            s_pendingConsoleMessages.Clear();
        }

        /// <summary>
        /// The main method of the dedicated logger thread.
        /// </summary>
        private static void Thread_Main()
        {
            while (true)
            {
                try
                {
                    Thread_OnTick();
                }
                finally
                {
                    // Wait for message notification
                    s_threadSignal.WaitOne();
                }
            }
        }

        /// <summary>
        /// The tick method of the dedicated logger thread.
        /// </summary>
        private static void Thread_OnTick()
        {
            while(s_pendingMessageQueue.TryDequeue(out LogMessageInfo msg))
            {
                if (!msg.Options.SuppressLogToFile)
                {
                    WriteToFile(msg.Level, msg.Message);
                }

                if (!msg.Options.SuppressLogToConsole)
                {
                    WriteToConsole(msg.Level, msg.Message);
                }
            }
        }

        /// <summary>
        /// Writes a given message to the log file.
        /// </summary>
        /// <param name="level">The severity.</param>
        /// <param name="message">The message.</param>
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

        /// <summary>
        /// Writes a given message to the console.
        /// </summary>
        /// <remarks>
        /// Messages with <see cref="Level.Debug"/> and <see cref="Level.Info"/> severity will only be send in debug builds.
        /// </remarks>
        /// <param name="level">The severity.</param>
        /// <param name="message">The message.</param>
        private static void WriteToConsole(Level level, params string[] message)
        {
            var console = AppDomain.CurrentDomain.GetData("Console") as Console;

#if !DEBUG
            if (level == Level.Debug || level == Level.Info)
            {
                return;
            }
#endif

            if (console == null)
            {
                s_pendingConsoleMessages.Add(new LogMessageInfo(level, message));
                return;
            }

            console.Print(level, string.Join(string.Empty, message));
        }


        /// <summary>
        /// Notifies the dedicated worker thread that a new message was added to the queue.
        /// </summary>
        /// <remarks>
        /// Also ensures that the dedicated logger thread exists and is running.
        /// </remarks>
        private static void Notify()
        {
            // Tell our logger thread to wake again.
            s_threadSignal?.Set();
        }
    }
}
