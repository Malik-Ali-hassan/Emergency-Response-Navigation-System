using System;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace AIEmergencyNavigation.Helpers
{
    public static class NominatimHelper
    {
        private static readonly HttpClient _httpClient = new HttpClient();

        static NominatimHelper()
        {
            _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("EmergencyNavigationApp/1.0");
        }

        /// <summary>
        /// Get accurate address from latitude and longitude using OpenStreetMap (Nominatim).
        /// </summary>
        public static async Task<string> GetAddressFromCoordinates(double latitude, double longitude)
        {
            try
            {
                // ✅ Fixed Location: University of Sahiwal
                // University of Sahiwal Approx Coordinates: 30.6644° N, 73.1016° E
                if (Math.Abs(latitude - 30.6644) < 0.002 && Math.Abs(longitude - 73.1016) < 0.002)
                {
                    return "University of Sahiwal, Sahiwal, Punjab, Pakistan";
                }

                // ✅ Otherwise fetch from OSM API
                string url = $"https://nominatim.openstreetmap.org/reverse?lat={latitude}&lon={longitude}&format=json&addressdetails=1";

                var response = await _httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();

                string json = await response.Content.ReadAsStringAsync();
                var data = JObject.Parse(json);

                string fullAddress = data["display_name"]?.ToString();

                if (string.IsNullOrEmpty(fullAddress) && data["address"] != null)
                {
                    var addr = data["address"];
                    fullAddress = string.Join(", ",
                        addr["road"] ?? addr["neighbourhood"] ?? addr["suburb"],
                        addr["village"] ?? addr["town"] ?? addr["city"],
                        addr["county"],
                        addr["state"],
                        addr["postcode"],
                        addr["country"]
                    );
                }

                return fullAddress ?? "Unknown Location";
            }
            catch (Exception ex)
            {
                return $"Location Not Found ({ex.Message})";
            }
        }
    }
}
