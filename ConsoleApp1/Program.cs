using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

class Program
{
    static void Main(string[] args)
    {
        int port = 5000;
        TcpListener server = new TcpListener(IPAddress.Any, port);

        server.Start();
        Console.WriteLine($"[MacMini Sim] Server started on port {port}. Waiting for IPC...");

        while (true)
        {
            try
            {
                TcpClient client = server.AcceptTcpClient();
                Console.WriteLine("[MacMini Sim] Client connected!");
                Thread t = new Thread(new ParameterizedThreadStart(HandleClient));
                t.Start(client);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Error] {ex.Message}");
            }
        }
    }

    static void HandleClient(object obj)
    {
        TcpClient client = (TcpClient)obj;
        NetworkStream stream = client.GetStream();

        // Use a larger buffer to capture full multi-line payloads
        byte[] buffer = new byte[16384];
        int bytesRead;

        try
        {
            while ((bytesRead = stream.Read(buffer, 0, buffer.Length)) != 0)
            {
                string received = Encoding.ASCII.GetString(buffer, 0, bytesRead);
                Console.WriteLine("------------------------------------------------");
                Console.WriteLine($"[Received ({bytesRead} bytes)]:\n{received}");

                string response = string.Empty;

                // --- CASE 1: Initial Query (SFC Check) ---
                if (received.Contains("QUERY_4_SFC") && received.Contains("carrier_query"))
                {
                    Console.WriteLine("[Processing] Valid SFC Query detected.");
                    response = "0 SFC_OK 1.J85HNT00000000IS01,OK;2.J85HNT00000000IS02,OK;3.J85HNT00000000IS03,OK;4.NA,1;5.NA,1;6.NA,1;7.NA,1;8.NA,1;9.NA,1;10.NA,1;11.NA,1;12.NA,1";
                }
                // --- CASE 2: Result Data Submission (starts with _{) ---
                else if (received.TrimStart().StartsWith("_{"))
                {
                    Console.WriteLine("[Processing] Data Submission detected.");

                    // Generate Timestamp: [HH:mm:ss:fff]
                    string stamp = DateTime.Now.ToString("HH:mm:ss:fff");

                    // Format: [Time] :ok@{success}@ + Original Payload
                    // Note: Your requirement says "add just [time] :ok@{success}@ in front of that"
                    response = $"[{stamp}] :ok@{{success}}@{received}";
                }
                // --- CASE 3: Unknown ---
                else
                {
                    Console.WriteLine("[Warning] Unknown format.");
                    response = "ERROR: Unknown Command";
                }

                if (!string.IsNullOrEmpty(response))
                {
                    byte[] msg = Encoding.ASCII.GetBytes(response);
                    stream.Write(msg, 0, msg.Length);
                    Console.WriteLine($"\n[Sent Response]:\n{response}");
                }
                Console.WriteLine("------------------------------------------------\n");
            }
        }
        catch (Exception e)
        {
            Console.WriteLine($"[Connection Closed] {e.Message}");
        }
        finally
        {
            client.Close();
        }
    }

   

}