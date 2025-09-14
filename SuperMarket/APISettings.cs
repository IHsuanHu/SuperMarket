using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SuperMarket
{
    internal class APISettings
    {
        public static readonly string ApiKey= "AIzaSyAE3yUxPvXX_n_GT-1qoYdgULiKvBX9zGU";
        public static readonly string GenerateContentEndpoint= "https://generativelanguage.googleapis.com/v1beta/models/gemini-2.0-flash:generateContent";
        public static readonly string EmbeddingEndpoint = "https://generativelanguage.googleapis.com/v1beta/models/gemini-embedding-001:embedContent";

    }
}
