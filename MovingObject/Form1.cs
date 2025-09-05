using System;
using System.Collections.Generic;
using System.Drawing;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MovingObject
{
    public partial class Form1 : Form
    {
        Pen red = new Pen(Color.Red);
        Rectangle rect = new Rectangle(20, 20, 30, 30);
        SolidBrush fillBlue = new SolidBrush(Color.Blue);
        int slide = 10;

        private TcpListener listener;
        private readonly List<TcpClient> clients = new List<TcpClient>();
        private CancellationTokenSource serverCts = new CancellationTokenSource();

        public Form1()
        {
            InitializeComponent();
            timer1.Interval = 50;
            timer1.Enabled = true;

            listener = new TcpListener(IPAddress.Any, 5000);
            listener.Start();
            _ = Task.Run(() => AcceptLoopAsync(serverCts.Token));

            this.FormClosing += Form1_FormClosing;
        }

        // Loop untuk menerima client baru
        private async Task AcceptLoopAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    var tcp = await listener.AcceptTcpClientAsync().ConfigureAwait(false);
                    lock (clients) { clients.Add(tcp); }
                    _ = Task.Run(() => MonitorClientAsync(tcp, token));
                }
                catch (ObjectDisposedException) { break; }
                catch { }
            }
        }

        private async Task MonitorClientAsync(TcpClient client, CancellationToken token)
        {
            try
            {
                var ns = client.GetStream();
                var buffer = new byte[1];
                while (!token.IsCancellationRequested && client.Connected)
                {
                    int r = await ns.ReadAsync(buffer, 0, buffer.Length, token).ConfigureAwait(false);
                    if (r == 0) break;
                }
            }
            catch { }
            finally
            {
                lock (clients) { clients.Remove(client); client.Close(); }
            }
        }

        // Kirim posisi ke semua client
        private void BroadcastPosition()
        {
            string msg = $"{rect.X},{rect.Y}\n";
            byte[] data = Encoding.ASCII.GetBytes(msg);

            lock (clients)
            {
                for (int i = clients.Count - 1; i >= 0; i--)
                {
                    var c = clients[i];
                    if (!c.Connected) { clients.RemoveAt(i); continue; }
                    try
                    {
                        c.GetStream().Write(data, 0, data.Length);
                    }
                    catch
                    {
                        clients.RemoveAt(i);
                    }
                }
            }
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            back();
            rect.X += slide;
            Invalidate();
            BroadcastPosition();
        }

        private void back()
        {
            if (rect.X >= this.Width - rect.Width * 2)
                slide = -10;
            else if (rect.X <= rect.Width / 2)
                slide = 10;
        }

        private void Form1_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.DrawRectangle(red, rect);
            g.FillRectangle(fillBlue, rect);
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            serverCts.Cancel();
            try { listener?.Stop(); } catch { }
            lock (clients)
            {
                foreach (var c in clients) try { c.Close(); } catch { }
                clients.Clear();
            }
        }
    }
}
