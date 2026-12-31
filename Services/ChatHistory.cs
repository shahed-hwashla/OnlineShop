using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace OnlineShop.Services
{
    // One message of the chat. Role is "customer" or "assistant".
    public record ChatTurn(string Role, string Text);

    // The last messages of the chat. They are kept in the Session (on the server),
    // so the AI can understand follow-up questions such as "it doesn't matter, a good phone".
    public static class ChatHistory
    {
        private const string SessionKey = "ChatHistory";
        private const int MaxMessages = 6;

        public static List<ChatTurn> Load(ISession session)
        {
            var json = session.GetString(SessionKey);
            return json == null
                ? new List<ChatTurn>()
                : JsonSerializer.Deserialize<List<ChatTurn>>(json) ?? new List<ChatTurn>();
        }

        // Saves the customer's question and the shop's answer, and keeps only the last 6 messages
        public static void AddExchange(ISession session, string question, string answer)
        {
            var turns = Load(session);
            turns.Add(new ChatTurn("customer", question));
            turns.Add(new ChatTurn("assistant", answer));

            while (turns.Count > MaxMessages)
            {
                turns.RemoveAt(0);
            }

            session.SetString(SessionKey, JsonSerializer.Serialize(turns));
        }

        // "New chat", login and logout start with an empty history
        public static void Clear(ISession session) => session.Remove(SessionKey);
    }
}
