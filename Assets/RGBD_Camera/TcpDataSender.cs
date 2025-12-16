using UnityEngine;
using System.Net.Sockets;
using System.Net;
using System.IO;
using System;
using System.Threading;
using UnityEngine.Rendering;


public class TcpDataSender : MonoBehaviour
{
    private TcpClient client;
    private NetworkStream stream;
    private bool isConnected = false;

    public string serverIP = "127.0.0.1";
    public int port = 25001; // 5005
    public int reconnectDelayMs = 1000; // wait 1sec for reconnect attempt

    void Start()
    {
        ConnectToServer();
    }

    private void ConnectToServer()
    {
        while (!isConnected)
        {
            try
            {
                Debug.Log("Attempting to connect to server...");
                client = new TcpClient();
                client.Connect(IPAddress.Parse(serverIP), port);
                stream = client.GetStream();
                isConnected = true;
                Debug.Log("Connected to server.");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Connection failed: " + ex.Message);
                Thread.Sleep(reconnectDelayMs);
            }
        }
    }

    public void SendImages(byte[] rgbBytes, byte[] depthBytes, string timestamp, string saveFolder)
    {
        if (!isConnected || stream == null)
        {
            Debug.LogWarning("Cannot send data: Not connected to server.");
            return;
        }

        try
        {
            using (MemoryStream ms = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(ms))
            {
                // Send timestamp string (length-prefixed)
                byte[] tsBytes = System.Text.Encoding.UTF8.GetBytes(timestamp);
                writer.Write(tsBytes.Length);
                writer.Write(tsBytes);

                // Send saveFolder string (length-prefixed)
                byte[] sfBytes = System.Text.Encoding.UTF8.GetBytes(saveFolder);
                writer.Write(sfBytes.Length);
                writer.Write(sfBytes);

                // RGB image
                writer.Write(rgbBytes.Length);
                writer.Write(rgbBytes);

                // Depth image
                writer.Write(depthBytes.Length);
                writer.Write(depthBytes);

                // Send packet with size prefix
                byte[] finalPacket = ms.ToArray();
                byte[] sizePrefix = BitConverter.GetBytes(finalPacket.Length);
                stream.Write(sizePrefix, 0, sizePrefix.Length);
                stream.Write(finalPacket, 0, finalPacket.Length);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError("Send error: " + ex.Message);
        }
    }


    void OnApplicationQuit()
    {
        stream?.Close();
        client?.Close();
    }
}
