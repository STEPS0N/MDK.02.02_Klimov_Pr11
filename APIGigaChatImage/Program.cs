using APIGigaChatImage.Classes;
using APIGigaChatImage.Models.Response;
using Newtonsoft.Json;
using System.Text;
using System.Text.RegularExpressions;

namespace APIGigaChatImage
{
    internal class Program
    {
        static string ClientId = "01a22642-9ba8-7940-8e5a-367773ff3310";
        static string AuthorisationKey = "MDFhMjI2NDItOWJhOC03OTQwLThlNWEtMzY3NzczZmYzMzEwOjMyMzFkOTQ1LTc3N2UtNDY5NC1iNGE3LTA0YjgxODhlMTM5Zg==";

        static async Task Main(string[] args)
        {
            string Token = await GetToken(ClientId, AuthorisationKey);

            if (Token == null)
            {
                Console.WriteLine("Не удалось получить токен");
                return;
            }

            while (true)
            {
                Console.Write("Запрос: ");
                string Message = Console.ReadLine();

                string img = await GenerateImage(Token, Message);

                if (img != null)
                {
                    await DownloadImage(Token, img);
                }
                else
                {
                    Console.WriteLine("Картинка не была сгенерирована. (См. сообщение об ошибке выше)");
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

        public static async Task DownloadImage(string token, string fileId)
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
                        Console.WriteLine($"Картинка: {fullPath}\n");

                        WallpaperSetter.SetWallpaper(fullPath);
                    }
                }
            }
        }
    }
}
