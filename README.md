### SuperMarket

Supermarket Support System with Gemini AI & Redis Vector Search
==============================================================

Overview
--------
This is a Windows Forms C# application that provides a comprehensive supermarket management system with chat-based AI support. It integrates:

- **MySQL** as the primary database for product, customer, order, and inventory data.
- **Redis** with Redisearch for vector-based similarity search.
- **Google Gemini API** for natural language understanding and generating answers based on database context.
- **Embedding Service** that converts text data into vectors for similarity search.
- **Rate limiting and retry logic** for stable and efficient API calls.

Features
--------
- Secure Login Screen for user authentication and access control.
- Full CRUD (Create, Read, Update, Delete) operations for Products, Customers, Orders, and Inventory management.
- Simple Dashboard displaying statistics such as total counts of products, customers, orders, and inventory items.
- Hybrid Search Strategy:
 > Primary use of Redis vector similarity search for fast semantic retrieval.
 > Automatic fallback to MySQL keyword search when Redis is unavailable or encounters errors (ensures robustness).
 > Searches span multiple tables: products, customers, orders, inventory.
- Cache and rate-limit embedding API calls to avoid exceeding usage limits.
- Use Redis Hashes to store product details and their corresponding embedding vectors.
- Create and manage Redisearch vector indexes for fast similarity search.
- Call Gemini API with a constructed prompt including retrieved context for accurate AI responses.
- Retry API calls with exponential backoff when hitting rate limits (HTTP 429).
- Support for multi-table data indexing (products, customers, orders, inventory).
- Chat UI with user input, chat history, and asynchronous AI responses.

Setup & Usage
-------------
### Prerequisites
- **MySQL** database with the supermarket schema and data.
- **Redis Stack** with Redisearch module enabled.
- **Google Cloud API Key** for Gemini embedding and text generation.
- .NET Framework supporting Windows Forms.

### Configuration
- Update MySQL connection string
- Update Gemini API key and endpoint

### Running the Application
1. Start the app.
2. On startup:
 - Initialize Redis connection.
 - Build Redis vector indexes for products, customers, orders, and inventory (once only).
 - Load and index data embeddings into Redis from MySQL.
3. User queries can be entered naturally (e.g., "price of apple", "orders for customer 123").
4. The system tries Redis vector search first:
 - Converts query to embedding vector.
 - Searches Redis indexes for top semantic matches.
 - Retrieves detailed info from Redis hashes.
 - If Redis is down or errors occur, automatically fallback to MySQL keyword search across all relevant tables.
5. Construct prompt from retrieved context, call Gemini API for AI-generated reply.
6. Display AI response in chat window.

### Settings up Redis database
1. Install Docker Desktop from https://www.docker.com/products/docker-desktop/
2. In cmd prompt, run:
   ```
   doceker pull redis/redis-stack
   ```
3. In cmd prompt, run:
   ```
   docker run -d --name redis-stack -p 6379:6379 -p 8001:8001 redis/redis-stack
   ``` 
   6379 is the default Redis port, 8001 is for RedisInsight web UI.
4. In cmd prompt, run:
   ```
   docker ps
   ```
   Make sure the container is running.	

Key Components
--------------
### Embedding Service
- Converts text data to float[] embedding vectors using Gemini embedding API.
- Embeddings cached locally to reduce redundant calls.
- Rate limited to 1 call every 0.5 seconds.

### Redisearch Vector Index
- Stores product data as Redis Hashes with associated float32 vectors.
- Vector index created using FLAT method with cosine similarity metric.
- Supports KNN search to find the most similar products.

### Gemini API Integration
- Calls Gemini’s text generation model with a prompt containing retrieved context.
- Handles API errors with retries and exponential backoff.

### Chat UI
- Windows Forms interface with a chat history box and input box.
- Sends queries asynchronously, displays bot responses.

Notes
-----
- Vector dimension is 3072 — adjust your embedding parsing accordingly.
- The Redis vector index creation deletes the old index if it exists to avoid conflicts.
- Exponential backoff delays retries on API rate limits: 0.5s, 1s, 2s, 4s, 8s.
- Currently, embedding extraction and prompt building are customized for Gemini API response format.