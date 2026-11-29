using APIGigaChatImage.Classes;
using APIGigaChatImage.Models.Response;
using Newtonsoft.Json;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace WPF
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        string ClientId = "01a22642-9ba8-7940-8e5a-367773ff3310";
        string AuthorisationKey = "MDFhMjI2NDItOWJhOC03OTQwLThlNWEtMzY3NzczZmYzMzEwOjMyMzFkOTQ1LTc3N2UtNDY5NC1iNGE3LTA0YjgxODhlMTM5Zg==";

        public MainWindow()
        {
            InitializeComponent();
        }

        private async void Generate(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(tbPrompt.Text))
            {
                MessageBox.Show("Введите описание!");
                return;
            }
            else if (cbStyle.SelectedItem == null)
            {
                MessageBox.Show("Выберите стиль!");
                return;
            }
            else if (cbPalitra.SelectedItem == null)
            {
                MessageBox.Show("Выберите палитру!");
                return;
            }
            else if (cbAspect.SelectedItem == null)
            {
                MessageBox.Show("Выберите формат изображения!");
                return;
            }
            else
            {
                string style = ((ComboBoxItem)cbStyle.SelectedItem).Content.ToString();
                string palitra = ((ComboBoxItem)cbPalitra.SelectedItem).Content.ToString();
                string aspect = ((ComboBoxItem)cbAspect.SelectedItem).Content.ToString();

                string prompt = $"{tbPrompt.Text}. Стиль: {style}. Цветовая палитра: {palitra}. Формат изображения: {aspect}.";

                btnGenerate.IsEnabled = false;
                btnGenerate.Content = "Подождите...";

                try
                {
                    string token = await GetToken(ClientId, AuthorisationKey);

                    btnGenerate.Content = "Рисуем...";
                    string fileId = await GenerateImage(token, prompt);

                    btnGenerate.Content = "Скачиваем...";
                    string filePath = await DownloadImage(token, fileId);

                    if (filePath != null)
                    {
                        WallpaperSetter.SetWallpaper(filePath);
                        MessageBox.Show($"Картинка сохранена и установлена на рабочий стол.");
                        btnGenerate.IsEnabled = true;
                        btnGenerate.Content = "Сгенерировать";
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка: {ex.Message}");
                }
            }
        }

        public static async Task<string> GetToken(string rqUID, string bearer)
        {
            string ReturnToken = null;
            string Url = "https://ngw.devices.sberbank.ru:9443/api/v2/oauth";

            using (HttpClientHandler Handler = new HttpClientHandler())
            {
                Handler.ServerCertificateCustomValidationCallback = (message, cert, chain, sslPolicyErrors) => true;

                using (HttpClient Client = new HttpClient(Handler))
                {
                    HttpRequestMessage Request = new HttpRequestMessage(HttpMethod.Post, Url);

                    Request.Headers.Add("Accept", "application/json");
                    Request.Headers.Add("RqUID", rqUID);
                    Request.Headers.Add("Authorization", $"Bearer {bearer}");

                    var Data = new List<KeyValuePair<string, string>>
                    {
                        new KeyValuePair<string, string>("scope", "GIGACHAT_API_PERS")
                    };

                    Request.Content = new FormUrlEncodedContent(Data);

                    HttpResponseMessage Response = await Client.SendAsync(Request);

                    if (Response.IsSuccessStatusCode)
                    {
                        string ResponseContent = await Response.Content.ReadAsStringAsync();
                        ResponseToken Token = JsonConvert.DeserializeObject<ResponseToken>(ResponseContent);
                        ReturnToken = Token.access_token;
                    }
                }
            }
            return ReturnToken;
        }

        public static async Task<string> GenerateImage(string token, string prompt)
        {
            string Url = "https://gigachat.devices.sberbank.ru/api/v1/chat/completions";

            using (HttpClientHandler Handler = new HttpClientHandler())
            {
                Handler.ServerCertificateCustomValidationCallback = (message, cert, chain, sslPolicyErrors) => true;

                using (HttpClient Client = new HttpClient(Handler))
                {
                    HttpRequestMessage Request = new HttpRequestMessage(HttpMethod.Post, Url);

                    Request.Headers.Add("Accept", "application/json");
                    Request.Headers.Add("Authorization", $"Bearer {token}");

                    var data = new
                    {
                        model = "GigaChat",
                        messages = new[]
                        {
                            new { role = "system", content = "Ты — художник. Твоя задача — генерировать изображения по запросу пользователя." },
                            new { role = "user", content = prompt }
                        },
                        function_call = "auto"
                    };

                    string JsonContent = JsonConvert.SerializeObject(data);

                    Request.Content = new StringContent(JsonContent, Encoding.UTF8, "application/json");

                    HttpResponseMessage Response = await Client.SendAsync(Request);

                    string ResponseContent = await Response.Content.ReadAsStringAsync();

                    if (Response.IsSuccessStatusCode)
                    {
                        Console.WriteLine("\n[Ответ от GigaChat]: " + ResponseContent + "\n");

                        Match match = Regex.Match(ResponseContent, @"<img\s+src=\\?""([^\\""]+)");

                        if (match.Success)
                        {
                            return match.Groups[1].Value;
                        }
                        else
                        {
                            Console.WriteLine(ResponseContent);
                            return null;
                        }
                    }
                    else
                    {
                        Console.WriteLine($"Ошибка HTTP: {Response.StatusCode}");
                        return null;
                    }
                }
            }
        }

        public static async Task<string> DownloadImage(string token, string fileId)
        {
            string Url = $"https://gigachat.devices.sberbank.ru/api/v1/files/{fileId}/content";

            using (HttpClientHandler Handler = new HttpClientHandler())
            {
                Handler.ServerCertificateCustomValidationCallback = (message, cert, chain, sslPolicyErrors) => true;

                using (HttpClient Client = new HttpClient(Handler))
                {
                    HttpRequestMessage Request = new HttpRequestMessage(HttpMethod.Get, Url);

                    Request.Headers.Add("Accept", "application/jpg");
                    Request.Headers.Add("Authorization", $"Bearer {token}");

                    HttpResponseMessage Response = await Client.SendAsync(Request);

                    if (Response.IsSuccessStatusCode)
                    {
                        byte[] imgByte = await Response.Content.ReadAsByteArrayAsync();

                        string fileName = fileId + ".jpg";

                        string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                        string fullPath = Path.Combine(desktopPath, fileName);

                        File.WriteAllBytes(fullPath, imgByte);

                        return fullPath;
                    }
                }
            }
            return null;
        }
    }
}