using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AIEmergencyNavigation.Models;
using AIEmergencyNavigation.Data;
using AIEmergencyNavigation.AI;
using System.Security.Claims;
using System.Text.Json;
using System.Text;

namespace AIEmergencyNavigation.Controllers
{
    [Authorize]
    public class RouteController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IHttpClientFactory _httpFactory;

        public RouteController(ApplicationDbContext context, IHttpClientFactory httpFactory)
        {
            _context = context;
            _httpFactory = httpFactory;
        }

        [HttpGet]
        public IActionResult SuggestRoute()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("Route/SuggestRouteAjax")]
        public async Task<IActionResult> SuggestRouteAjax([FromBody] RouteSuggestion input)
        {
            if (input == null)
                return BadRequest(new { error = "Invalid input" });

            if (string.IsNullOrWhiteSpace(input.EmergencyType))
                input.EmergencyType = "Ambulance";

            string amenityTag = input.EmergencyType?.ToLowerInvariant() switch
            {
                var s when s.Contains("ambulance") => "hospital",
                var s when s.Contains("fire") => "fire_station",
                var s when s.Contains("police") => "police",
                _ => "hospital"
            };

            double lat = input.CurrentLat;
            double lon = input.CurrentLng;

            if (lat == 0 || lon == 0)
                return BadRequest(new { error = "Current location coordinates required." });

            var centers = new List<object>();
            bool onlineSuccess = false;

            // ✅ Try Online API First
            try
            {
                var client = _httpFactory.CreateClient();
                var radius = 4000;
                var overpassQuery = $@"[out:json][timeout:15];
(
  node[""amenity""=""{amenityTag}""](around:{radius},{lat},{lon});
  way[""amenity""=""{amenityTag}""](around:{radius},{lat},{lon});
  relation[""amenity""=""{amenityTag}""](around:{radius},{lat},{lon});
);
out center 10;";

                var content = new StringContent(overpassQuery, Encoding.UTF8, "application/x-www-form-urlencoded");
                var resp = await client.PostAsync("https://overpass-api.de/api/interpreter", content);
                resp.EnsureSuccessStatusCode();
                var json = await resp.Content.ReadAsStringAsync();

                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("elements", out var elements))
                {
                    foreach (var el in elements.EnumerateArray().Take(12))
                    {
                        string name = null;
                        if (el.TryGetProperty("tags", out var tags) && tags.TryGetProperty("name", out var n))
                        {
                            name = n.GetString();
                        }
                        if (string.IsNullOrWhiteSpace(name))
                            name = $"{amenityTag} (unnamed)";

                        double itemLat = 0, itemLon = 0;
                        if (el.TryGetProperty("lat", out var latEl) && el.TryGetProperty("lon", out var lonEl))
                        {
                            itemLat = latEl.GetDouble();
                            itemLon = lonEl.GetDouble();
                        }
                        else if (el.TryGetProperty("center", out var centerEl))
                        {
                            itemLat = centerEl.GetProperty("lat").GetDouble();
                            itemLon = centerEl.GetProperty("lon").GetDouble();
                        }

                        double distanceKm = HaversineDistanceKm(lat, lon, itemLat, itemLon);

                        centers.Add(new
                        {
                            name,
                            lat = itemLat,
                            lon = itemLon,
                            type = "online",
                            distanceKm = Math.Round(distanceKm, 3)
                        });
                    }
                }

                if (centers.Any()) onlineSuccess = true;
            }
            catch
            {
                // Ignore here → fallback below
            }

            // ✅ If online failed → use Offline DB (EmergencyCenter)
            if (!onlineSuccess)
            {
                var offlineCenters = _context.EmergencyCenters
                    .Where(c => c.Type.ToLower() == amenityTag.ToLower())
                    .ToList();

                foreach (var c in offlineCenters)
                {
                    double distanceKm = HaversineDistanceKm(lat, lon, c.Latitude, c.Longitude);

                    centers.Add(new
                    {
                        name = c.Name,
                        lat = c.Latitude,
                        lon = c.Longitude,
                        type = "offline",
                        distanceKm = Math.Round(distanceKm, 3)
                    });
                }
            }

            // ✅ Convert centers into RouteLocations for AI Helper
            var routeLocations = centers.Select(c =>
            {
                var jsonStr = JsonSerializer.Serialize(c);
                var jsonEl = JsonSerializer.Deserialize<JsonElement>(jsonStr);
                return new RouteLocation
                {
                    Name = jsonEl.GetProperty("name").GetString() ?? "Unknown",
                    Latitude = jsonEl.GetProperty("lat").GetDouble(),
                    Longitude = jsonEl.GetProperty("lon").GetDouble()
                };
            }).ToList();

            string locationAddress = input.CurrentLocation ??
                $"{lat.ToString(System.Globalization.CultureInfo.InvariantCulture)}, {lon.ToString(System.Globalization.CultureInfo.InvariantCulture)}";

            string aiRawSuggestion = RouteAIHelper.GetSuggestedRoute(
                input.EmergencyType,
                lat,
                lon,
                locationAddress,
                routeLocations
            );

            string suggestedRoute = $"🚨 Emergency: {input.EmergencyType}. {aiRawSuggestion}";

            // ✅ Save to DB (History)
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var history = new RouteHistory
            {
                UserId = userId,
                CurrentLocation = input.CurrentLocation,
                ToLocation = input.ToLocation,
                EmergencyType = input.EmergencyType,
                SuggestedRoute = suggestedRoute,
                SuggestedAt = DateTime.UtcNow
            };
            _context.RouteHistory.Add(history);
            await _context.SaveChangesAsync();

            return Json(new { suggestedRoute, centers });
        }

        // ✅ NEW: ViewHistory method
        [HttpGet]
        public IActionResult ViewHistory()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var history = _context.RouteHistory
                                  .Where(r => r.UserId == userId)
                                  .OrderByDescending(r => r.SuggestedAt)
                                  .ToList();

            return View(history);
        }

        private static double HaversineDistanceKm(double lat1, double lon1, double lat2, double lon2)
        {
            double R = 6371;
            double dLat = ToRad(lat2 - lat1);
            double dLon = ToRad(lon2 - lon1);
            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                       Math.Cos(ToRad(lat1)) * Math.Cos(ToRad(lat2)) *
                       Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            return R * c;
        }

        private static double ToRad(double deg) => deg * (Math.PI / 180.0);
    }
}
