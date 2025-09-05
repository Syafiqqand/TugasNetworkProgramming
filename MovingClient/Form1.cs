using System;
using System.Drawing;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MovingClient
{
    public class Form1 : Form
    {
        Pen red = new Pen(Color.Red);
        SolidBrush fillBlue = new SolidBrush(Color.Blue);
        Rectangle rect = new Rectangle(20, 20, 30, 30);

        TcpClient client;
        NetworkStream stream;

        public Form1()
        {
            // setting form manual (karena tanpa Designer)
            this.Text = "Client Viewer";
            this.DoubleBuffered = true;
            this.Width = 600;
            this.Height = 400;

            // connect ke server
            ConnectToServer("127.0.0.1", 5000);
        }

        private async void ConnectToServer(string ip, int port)
        {
            try
            {
                client = new TcpClient();
                await client.ConnectAsync(ip, port);
                stream = client.GetStream();
                byte[] buffer = new byte[1024];

                await Task.Run(() =>
                {
                    while (true)
                    {
                        try
                        {
                            int bytesRead = stream.Read(buffer, 0, buffer.Length);
                            if (bytesRead == 0) break;

                            string msg = Encoding.ASCII.GetString(buffer, 0, bytesRead).Trim();
                            var parts = msg.Split(',');
                            if (parts.Length == 2 &&
                                int.TryParse(parts[0], out int x) &&
                                int.TryParse(parts[1], out int y))
                            {
                                rect.X = x;
                                rect.Y = y;
                                this.Invoke((MethodInvoker)(() => this.Invalidate()));
                            }
                        }
                        catch { break; }
                    }
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal connect: " + ex.Message);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.DrawRectangle(red, rect);
            e.Graphics.FillRectangle(fillBlue, rect);
        }
    }
}
