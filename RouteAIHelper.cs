using System;
using System.Collections.Generic;
using System.Linq;

namespace AIEmergencyNavigation.AI
{
    public class RouteAIHelper
    {
        public static string GetSuggestedRoute(string emergencyType, double currentLat, double currentLng, string currentAddress, List<RouteLocation> locations)
        {
            var keywords = GetKeywordsForEmergency(emergencyType);

            var matched = locations
                .Where(loc => keywords.Any(k => loc.Name.Contains(k, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            if (!matched.Any())
                return $"🚫 No suitable emergency center found for type: {emergencyType}";

            var nearest = matched
                .OrderBy(loc => GetDistance(currentLat, currentLng, loc.Latitude, loc.Longitude))
                .FirstOrDefault();

            if (nearest == null)
                return $"⚠️ No nearby {emergencyType} center found.";

            double distanceKm = GetDistance(currentLat, currentLng, nearest.Latitude, nearest.Longitude);
            const double avgSpeedKmPerHour = 30.0;
            int estTime = (int)Math.Round(distanceKm / (avgSpeedKmPerHour / 60));

            return $"🚨 Emergency: {emergencyType}\n" +
                   $"📍 Nearest Center: {nearest.Name}\n" +
                   $"📏 Distance: {distanceKm:F1} km\n" +
                   $"⏳ Estimated Time: {estTime} mins\n" +
                   $"🗺️ Your Location: {currentAddress}";
        }

        private static List<string> GetKeywordsForEmergency(string emergencyType)
        {
            switch (emergencyType.ToLower())
            {
                case "fire":
                    return new List<string> { "Fire Station", "Civil Defence", "Rescue 1122" };
                case "accident":
                case "medical":
                case "hospital":
                case "ambulance":
                    return new List<string> { "Hospital", "Medical Center", "Clinic" };
                case "crime":
                case "police":
                    return new List<string> { "Police Station", "Police" };
                default:
                    return new List<string> { emergencyType };
            }
        }

        private static double GetDistance(double lat1, double lon1, double lat2, double lon2)
        {
            const double R = 6371;
            var dLat = ToRadians(lat2 - lat1);
            var dLon = ToRadians(lon2 - lon1);

            var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                    Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                    Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

            var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            return R * c;
        }

        private static double ToRadians(double angle) => angle * (Math.PI / 180);
    }

    public class RouteLocation
    {
        public required string Name { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
    }
}
