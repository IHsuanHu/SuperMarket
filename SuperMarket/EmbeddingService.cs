using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace SuperMarket
{
    /*
     * This function sends your input text to the API 
     * and returns a numeric vector (embedding) that represents the text’s meaning.
     */
    internal class EmbeddingService
    {
        private readonly string apiKey = APISettings.ApiKey;
        private readonly string endpoint = APISettings.EmbeddingEndpoint;
        

        public async Task<float[]> GetEmbeddingAsync(string text)
        {
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("x-goog-api-key", apiKey); //Set API key in request headers
                
                //Build the JSON payload
                var payload = new
                {
                    model = "models/gemini-embedding-001",
                    content = new
                    {
                        parts = new[]
                        {
                          new { text = text }
                }
                    }
                };

                var json = JsonSerializer.Serialize(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync(endpoint, content);

                response.EnsureSuccessStatusCode();

                var respJson = await response.Content.ReadAsStringAsync();

                using (var doc = JsonDocument.Parse(respJson))
                {
                    // Parse the embedding array; adjust the path according to the API response format.
                    var embeddingJson = doc.RootElement
                        .GetProperty("embedding")
                        .GetProperty("values");  // Note: "values" is the key name for the float array, depending on the official API response format.
                    
                    // Create a float array and copy the values.
                    float[] embedding = new float[embeddingJson.GetArrayLength()];
                    for (int i = 0; i < embedding.Length; i++)
                    {
                        embedding[i] = embeddingJson[i].GetSingle();
                    }
                    //Console.WriteLine($"Embedding dimension: {embedding.Length}");
                    return embedding; //embedding vector
                }
            }
        }
    }
}
