using System.ComponentModel;
using System.IO.Ports;
using System.Management;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace RCHourglassTransponderCheck
{
   
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    
    public partial class MainWindow : Window
    {
        ComPort cp;
        public MainWindow()
        {
            InitializeComponent();
            addportname();
           // iditem.DataContext = idLists;
        }




        private void addportname()
        {
            comport.Items.Clear();
            string[] ports1 = SerialPort.GetPortNames();
          
            foreach (string p in ports1)
            {
                if (p=="COM1") continue;
                comport.Items.Add(p);
            }
            
        
        }

        private void comport1_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }

        private void reportname(object sender, RoutedEventArgs e)
        {
            addportname();
        }


        List<IdList> idLists = new List<IdList>();
        private void Button_Click(object sender, RoutedEventArgs e)
        {
            count.Content="";
            string[] s = comport.Text.Split('-');
            cp = new ComPort(s[0]);
            cp.IsContinue = true;
            
            //cp.RxList.Clear();
            
            while (cp.IsContinue)
            {
               Thread.Sleep(500);               
            }
            //count.Content = cp.RxList.Distinct().Count().ToString()+"/"+cp.RxList.Count.ToString();
            string a = cp.RxList.Distinct().Count().ToString();
            string b = cp.RxList.Count.ToString();
            IdList idList = new IdList();
            idLists.Clear();
            foreach (string id in cp.RxList.Distinct())
            {
                idList.id = id;
                idList.counter = cp.RxList.Where(x => x == id).Count();
                idLists.Add(new IdList
                {
                   id = id,
                   counter = cp.RxList.Where(x => x == id).Count()
                }
                );          
                idList = new IdList();
            }
            iditem.DataContext = idLists;
            rxitems.DataContext = cp.rxTimes;
            iditem.Items.SortDescriptions.Add(new System.ComponentModel.SortDescription("counter", System.ComponentModel.ListSortDirection.Descending));
            
            iditem.Items.Refresh();
            count.Content=a+"/"+b;
            cp.counter=0;
            cp.Dispose();
            
            //cp.RxList.Clear();

        }
        public class IdList 
        {
            public string id { get; set; }
            public int counter { get; set; }
        }
        public class rxTime
        {
            public string id { get; set; }
            public string time { get; set; }
        }
    }
}