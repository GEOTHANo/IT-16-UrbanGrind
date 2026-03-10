using IT_15_UrbanGrind.Services;

namespace IT_15_UrbanGrind.Services
{
    public class WeatherSuggestionService : IWeatherSuggestionService
    {
        private readonly ILogger<WeatherSuggestionService> _logger;
        private static readonly Random _random = new();

        public WeatherSuggestionService(ILogger<WeatherSuggestionService> logger)
        {
            _logger = logger;
        }

        public WeatherSuggestion GetSuggestion(WeatherResult weather, string branchName)
        {
            var temp = weather.Temperature;
            var description = weather.WeatherDescription.ToLower();
            var isRaining = description.Contains("rain") || description.Contains("drizzle") || description.Contains("thunderstorm");
            var isCloudy = description.Contains("cloud") || description.Contains("overcast");
            
            // Special Case: Extreme Heat
            if (temp > 30)
            {
                return new WeatherSuggestion
                {
                    Title = "🥵 Beat the Heat!",
                    Message = GetRandomHotWeatherMessage(),
                    Emoji = "❄️",
                    ProductName = "Iced Caramel Macchiato",
                    PromoText = "Cool down with 20% off all iced drinks!",
                    BackgroundClass = "hot-weather",
                    ShowTimer = true,
                    DurationMinutes = 60
                };
            }

            // Case: Rainy Weather
            if (isRaining)
            {
                return new WeatherSuggestion
                {
                    Title = "☔ Rainy Day Comfort",
                    Message = GetRandomRainyMessage(),
                    Emoji = "☕",
                    ProductName = "Hot Caramel Macchiato",
                    PromoText = "Rainy day special: 25% off all hot drinks!",
                    BackgroundClass = "rainy-weather",
                    ShowTimer = true,
                    DurationMinutes = 120
                };
            }

            // Warm Weather (25-30°C)
            if (temp > 25)
            {
                return new WeatherSuggestion
                {
                    Title = "☀️ Perfect Day for Iced Coffee!",
                    Message = GetRandomWarmWeatherMessage(),
                    Emoji = "🧊",
                    ProductName = "Cold Brew with Vanilla",
                    PromoText = "Buy one iced coffee, get one free!",
                    BackgroundClass = "warm-weather",
                    ShowTimer = false
                };
            }

            // Mild/Cloudy Weather
            if (isCloudy || temp > 20)
            {
                return new WeatherSuggestion
                {
                    Title = isCloudy ? "☁️ Cloudy Comfort" : "🌤️ Just Right!",
                    Message = isCloudy ? "Perfect weather for our new Cloud Macchiato!" : GetRandomMildWeatherMessage(),
                    Emoji = isCloudy ? "☁️" : "☕",
                    ProductName = isCloudy ? "Cloud Macchiato" : "Caramel Latte",
                    PromoText = "Today only: Double loyalty points!",
                    BackgroundClass = isCloudy ? "cloudy-weather" : "mild-weather",
                    ShowTimer = false
                };
            }

            // Cool Weather (<20°C)
            return new WeatherSuggestion
            {
                Title = "🍂 Cozy Weather Alert!",
                Message = GetRandomCoolWeatherMessage(),
                Emoji = "🔥",
                ProductName = "Signature Hot Chocolate",
                PromoText = "Free pastry with any hot drink!",
                BackgroundClass = "cool-weather",
                ShowTimer = true,
                DurationMinutes = 90
            };
        }

        private string GetRandomHotWeatherMessage()
        {
            var messages = new[]
            {
                "🥵 The sun's blazing! Our Iced Caramel Macchiato is calling your name!",
                "🌞 Too hot to handle? We've got the coolest drinks in town!",
                "🔥 Melting? Come chill with our frosty Frappuccinos!",
                "🏖️ Beach weather = Iced coffee weather! Grab one now!",
                "😎 Stay cool, look cool with our Iced Salted Caramel!",
                "🧊 Ice ice baby! Our cold brews are ice-cold and ready!"
            };
            return messages[_random.Next(messages.Length)];
        }

        private string GetRandomWarmWeatherMessage()
        {
            var messages = new[]
            {
                "☀️ Warm sun, iced coffee, good times! ☕❄️",
                "🧊 The perfect temperature for our Nitro Cold Brew!",
                "😋 Sweet tooth calling? Try our Iced White Mocha!",
                "🍹 Like a vacation in a cup - try our Coconut Cold Brew!",
                "⚡ Need an energy boost? Our cold brew has 2x the caffeine!"
            };
            return messages[_random.Next(messages.Length)];
        }

        private string GetRandomMildWeatherMessage()
        {
            var messages = new[]
            {
                "🌤️ Perfect weather for a perfect cup!",
                "✨ Not too hot, not too cold - just right for our signature latte!",
                "🎵 Golden hour + golden roast = happiness in a cup!",
                "📚 Cozy weather alert! Grab a book and our Vanilla Latte!",
                "🌟 Our baristas' favorite weather for pulling the perfect espresso shot!"
            };
            return messages[_random.Next(messages.Length)];
        }

        private string GetRandomCoolWeatherMessage()
        {
            var messages = new[]
            {
                "🍂 Crisp air calls for warm hugs in a cup!",
                "🌬️ Cool breeze? Time for our Spiced Pumpkin Latte!",
                "🧣 Cozy up with our Caramel Brulee Latte!",
                "🔥 Warm your soul with our signature Hot Mocha!",
                "🧤 Cold hands, warm heart... and even warmer coffee!"
            };
            return messages[_random.Next(messages.Length)];
        }

        private string GetRandomRainyMessage()
        {
            var messages = new[]
            {
                "☔ Rainy days + Hot coffee = Perfect match! Come on in!",
                "🌈 Every rain cloud has a coffee-colored lining!",
                "💧 Pitter patter, let's get a latte!",
                "⛈️ Storm's outside, warmth's inside. Stay awhile!",
                "🌧️ Rain check? More like coffee check! 20% off all day!"
            };
            return messages[_random.Next(messages.Length)];
        }

        public List<WeatherSuggestion> GetAllSuggestions()
        {
            return new List<WeatherSuggestion>
            {
                new() { Title = "Hot Weather", Message = "Iced drinks on sale!", ProductName = "Iced Coffee" },
                new() { Title = "Rainy Day", Message = "Cozy drinks special!", ProductName = "Hot Latte" },
                new() { Title = "Cold Weather", Message = "Warm up with us!", ProductName = "Hot Chocolate" }
            };
        }
    }
}
