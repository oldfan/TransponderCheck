using System;
using System.IO.Ports;
using System.Linq;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;


namespace RCHourglassTransponderCheck
{
    
    public class ComPort
    {
        private SerialPort _serialPort;
        private Thread _txThread;
        private bool _continue = true;
        private string _rxBuffer = string.Empty; // 用於儲存不完整資料的緩衝區
        private readonly object _lock = new object(); // 用於鎖定共用資源
        public bool IsContinue = false;
        public int counter = 0;
        public LinkedList<MainWindow.rxTime> rxTimes = new LinkedList<MainWindow.rxTime>();

        public List<string> RxList = new List<string>();

        public ComPort(string comport)
        {
            try
            {
                _serialPort = new SerialPort(comport, 57600, Parity.None, 8, StopBits.One);
                _serialPort.NewLine = "\r\n"; // 設定行結束符
                _serialPort.DataReceived += DataReceivedHandler; // 註冊事件處理函式

                _serialPort.Open();
                Console.WriteLine($"序列埠 {comport} 已開啟。");

                // 啟動 TxThread，用於發送指令
                _txThread = new Thread(TxConsole);
                _txThread.IsBackground = true;
                _txThread.Start();
                counter = 0;
                Thread.Sleep(200);
                TxCommand("monitor mode");
                RxList.Clear();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error opening serial port：{ex.Message}");
                _continue = false;
            }

        }
        public int itemcount = 0;
        int j = 0;
        // 處理序列埠接收資料的事件
        private void DataReceivedHandler(object sender, SerialDataReceivedEventArgs e)
        {
            SerialPort sp = (SerialPort)sender;
            try
            {
                // ReadExisting() 讀取緩衝區中所有可用的資料
                string receivedData = sp.ReadExisting();
                counter=1;
                // 使用 lock 確保多執行緒存取共用資源時的安全性
                lock (_lock)
                {
                    _rxBuffer += receivedData; // 拼接新接收的資料
                    itemcount=1;
                    // 使用 NewLine 分割資料
                    var lines = _rxBuffer.Split("\r\n" );
                    string outnum = "";
                    // 處理完整的行 (除了最後一行)
                    for (int i = 0; i < lines.Length - 1; i++)
                    {
                        string line = lines[i];
                        if (!string.IsNullOrWhiteSpace(line))
                        {
                            bool t = false;
                            string id = line.Split('\t').ElementAtOrDefault(0);
                            if (id.Length != 24 )
                            {
                                continue;
                            }
                            
                            t=TransponderEncoding.decodeRC3TelegramWithCRC(TransponderEncoding.HexStringToBytes(id), out uint a, out uint b, out byte f);
                            if (!t)
                            {
                                outnum=a.ToString()+"❌";
                            }
                            else
                            {
                                outnum=a.ToString();
                            }
                            rxTimes.AddLast(new MainWindow.rxTime
                            {
                                counter =j,
                                time = line.Split('\t').ElementAtOrDefault(1),
                                id = id,
                                charlen = line.Split('\t').ElementAtOrDefault(0).Length,
                                idOk = outnum

                            });
                            j++;
                            itemcount++;
                            // 處理您的資料邏輯
                           // if (IsContinue)ProcessReceivedLine(line);
                        }
                    }

                    // 將最後一個不完整的行存回緩衝區
                    string st = lines[lines.Length - 1];
                    if (st!="" && !st.Contains("\r\n"))
                    {
                       _rxBuffer = lines[lines.Length - 1];
                    }
                    else
                    {
                        _rxBuffer = "";
                    }
                        //_rxBuffer = "";
                        //Thread.Sleep(200);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred while receiving and processing data：{ex.Message}");
            }
        }
        // 處理每一行的具體邏輯
        private void ProcessReceivedLine(string line)
        {
            // 您的處理邏輯，例如檢查長度並加入列表
            var parts = line.Split('\t');
            if (parts.Length > 0)
            {
                int length = parts[0].Length;
                if (length == 24)
                {
                    RxList.Add(parts[0]);
                    // 在這裡可以加入計數或停止邏輯
                    if (RxList.Count >= 4000)
                    {
                        // 達到指定數量後停止
                        IsContinue=false;
                       // Console.WriteLine("已接收超過 10000 筆資料，即將停止。");
                        Dispose();
                    }
                }
            }
        }

        // TxConsole 執行緒，可以持續發送指令
        private void TxConsole()
        {
            while (_continue)
            {
                // 這裡可以實現您的發送邏輯，例如讀取使用者輸入
                // Thread.Sleep(100);
            }
        }

        // 發送命令到序列埠
        public void TxCommand(string cmd)
        {
            if (_serialPort != null && _serialPort.IsOpen)
            {
                try
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(cmd + "\r\n");
                    _serialPort.Write(bytes, 0, bytes.Length);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"發送指令時發生錯誤：{ex.Message}");
                }
            }
        }

        // 實現 IDisposable 介面，用於正確釋放資源
        public void Dispose()
        {
            _continue = false;

            // 停止 TxThread
            if (_txThread != null && _txThread.IsAlive)
            {
                _txThread.Join();
            }

            // 關閉序列埠
            if (_serialPort != null && _serialPort.IsOpen)
            {
                _serialPort.DataReceived -= DataReceivedHandler; // 移除事件處理函式
                _serialPort.Close();
                _serialPort.Dispose();
            }
        }
        


      
      
        private const string PATTERN = @"([^A-Fa-f0-9]|\s+?)+";
        /// <summary>
        /// 判断十六进制字符串hex是否正确
        /// </summary>
        /// <param name="hex">十六进制字符串</param>
        /// <returns>true：不正确，false：正确</returns>
        private static bool IsIllegalHexadecimal(string hex)
        {
            return System.Text.RegularExpressions.Regex.IsMatch(hex, PATTERN);
        }
    }
    
}
