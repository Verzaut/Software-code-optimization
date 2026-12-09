using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;

namespace RefactoringExample
{
    public class Logger
    {
        private static string FormatMessage(string message)
        {
            return $"[LOG] {DateTime.UtcNow:o}: {message}";
        }

        public void LogToConsole(string message)
        {
            Console.WriteLine(FormatMessage(message));
        }

        public void LogToFile(string message)
        {
            try
            {
                File.AppendAllText("app.log", FormatMessage(message) + "\n");
            }
            catch (Exception)
            {
                Console.Error.WriteLine("Failed to write to log file");
            }
        }

        public void Log(string message)
        {
            LogToConsole(message);
            LogToFile(message);
        }
    }

    public static class RequestHandler
    {
        public static void Handle(HttpListenerContext context, Logger logger)
        {
            var request = context.Request;
            var response = context.Response;

            logger.LogToConsole($"Request received: {request.Url}");

            byte[] buffer = Encoding.UTF8.GetBytes("Hello World");
            response.ContentLength64 = buffer.Length;
            using (Stream output = response.OutputStream)
            {
                output.Write(buffer, 0, buffer.Length);
            }
        }
    }

    public class Server
    {
        public int ServerPort;
        public string ServerHost;
        private Logger logger;

        public Server(int port, string host)
        {
            this.ServerPort = port;
            this.ServerHost = host;
            this.logger = new Logger();
        }

        public void StartServer()
        {
            HttpListener listener = CreateListener();
            if (!TryStartListener(listener))
                return;

            this.logger.Log($"Server started at {this.ServerHost}:{this.ServerPort}");

            StartHeartbeat();
            RunRequestLoop(listener);
        }

        private HttpListener CreateListener()
        {
            HttpListener listener = new HttpListener();
            string prefix = $"http://{this.ServerHost}:{this.ServerPort}/";
            listener.Prefixes.Add(prefix);
            return listener;
        }

        private bool TryStartListener(HttpListener listener)
        {
            try
            {
                listener.Start();
                return true;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                return false;
            }
        }

        private void StartHeartbeat()
        {
            Timer timer = new Timer(
                state => { this.logger.LogToConsole("Server heartbeat"); },
                null, 60000, 60000);
        }

        private void RunRequestLoop(HttpListener listener)
        {
            while (true)
            {
                var context = listener.GetContext();
                RequestHandler.Handle(context, this.logger);
            }
        }
    }

    public static class ConfigLoader
    {
        public static void LoadConfig()
        {
            try
            {
                // ... загрузка конфигурации
                throw new Exception("Config file not found");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
            }
        }
    }

    public static class MiddlewareApplier
    {
        public static void ApplyMiddleware(Server server)
        {
            // ... применение middleware
        }
    }

    public static class Program
    {
        public static void Main(string[] args)
        {
            ConfigLoader.LoadConfig();

            var server = new Server(8080, "localhost");
            MiddlewareApplier.ApplyMiddleware(server);

            StartServerInBackground(server);
            Thread.Sleep(500);

            RunSmokeTest();
            Thread.Sleep(2000);

            Console.WriteLine("Main finished. Server may still be running in background thread.");
        }

        private static void StartServerInBackground(Server server)
        {
            Thread serverThread = new Thread(() => { server.StartServer(); });
            serverThread.IsBackground = true;
            serverThread.Start();
        }

        private static void RunSmokeTest()
        {
            try
            {
                var request = (HttpWebRequest)WebRequest.Create("http://localhost:8080/");
                request.Method = "GET";
                using (var response = (HttpWebResponse)request.GetResponse())
                using (var stream = response.GetResponseStream())
                using (var reader = new StreamReader(stream))
                {
                    string body = reader.ReadToEnd();
                    Console.WriteLine("Test request response body:");
                    Console.WriteLine(body);
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Test request failed: {ex.Message}");
            }
        }
    }
}