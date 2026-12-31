using Microsoft.AspNetCore.Mvc;
using OnlineShop.Services;
using OnlineShop.ViewModels;

namespace OnlineShop.Controllers
{
    // JSON API for the chat window. Guests can use it too.
    public class ChatController : Controller
    {
        private const int MaxQuestionLength = 500;

        private readonly ShoppingAssistant _assistant;
        private readonly CartService _cart;
        private readonly ILogger<ChatController> _logger;

        public ChatController(ShoppingAssistant assistant, CartService cart, ILogger<ChatController> logger)
        {
            _assistant = assistant;
            _cart = cart;
            _logger = logger;
        }

        // POST: /Chat/Ask   {"question": "Laptop under $800 with 16 GB RAM"}
        [HttpPost]
        public async Task<IActionResult> Ask([FromBody] ChatRequest? request)
        {
            var question = request?.Question?.Trim();

            if (string.IsNullOrEmpty(question))
                return BadRequest(new { error = "Please write a question." });

            if (question.Length > MaxQuestionLength)
                return BadRequest(new { error = $"The question is too long (up to {MaxQuestionLength} characters)." });

            try
            {
                var history = ChatHistory.Load(HttpContext.Session);
                var response = await _assistant.AnswerAsync(question, history, User.GetUserId());

                // Remember the exchange only when the AI answered
                ChatHistory.AddExchange(HttpContext.Session, question, response.Message);
                return Ok(response);
            }
            catch (AiUnavailableException ex)
            {
                // The details go to the log. The customer gets a short message, and the shop keeps working.
                _logger.LogWarning(ex, "AI assistant failed");
                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    new { error = "The assistant is not available right now. You can keep shopping and try again later." });
            }
        }

        // POST: /Chat/AddToCart   {"productId": 8, "quantity": 2}
        // Runs only when the customer presses the button. The same checks as the cart page apply.
        [HttpPost]
        public async Task<IActionResult> AddToCart([FromBody] AddToCartRequest? request)
        {
            if (User.IsAdmin())
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { error = "Administrators do not buy products." });
            }

            var error = await _cart.AddAsync(request?.ProductId ?? 0, request?.Quantity ?? 1);
            return error == null
                ? Ok(new { message = "Added to your cart." })
                : BadRequest(new { error });
        }

        // POST: /Chat/NewChat - forget the earlier messages of this chat
        [HttpPost]
        public IActionResult NewChat()
        {
            ChatHistory.Clear(HttpContext.Session);
            return Ok(new { message = "New chat started." });
        }
    }
}
