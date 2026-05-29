using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace SolarProject.Models
{
    public class OllamaClient
    {
        private static readonly HttpClient _httpClient = new();


        public async Task<string> AskAsync(string prompt)
        {   
            var response =await _httpClient.PostAsJsonAsync("HostLocalDoAgente",
                new
                {
                    model = "NomeDoModelo",
                    prompt = prompt,
                    stream = false,
                    options = new
                    {
                        num_predict = 250 //Maximo número de palavras por resposta.
                    }
                });

            var result =
                await response.Content.ReadAsStringAsync();

            return result;
        }
    }
}