using AuctionClient;

Console.WriteLine("Listening...");
Client client = new Client("127.0.0.1", 11000);
await client.StartAsync();