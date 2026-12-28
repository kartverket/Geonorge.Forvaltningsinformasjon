using Geonorge.Forvaltningsinformasjon.Core.Abstractions.Entities;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Geonorge.Forvaltningsinformasjon.Web.Models.Common
{
    public class MapViewModel
    {
        public class Service
        {
            public string Title { get; set; }
            public string ServiceType { get; set; }
            public string Url { get; set; }
            public Dictionary<string,string> CustomParameters { get; set; }
            public List<string> Layers { get; set; }

            public Service(string title, string serviceType, string url, List<string> layers, Dictionary<string, string> customParameters = null)
            {
                Title = title;
                ServiceType = serviceType;
                Url = url;
                CustomParameters = customParameters;
                Layers = layers;
            }
        }

        public const string ViewHeight = "500px";

        public string Latitude { get; set; } = "7202722.0";
        public string Longitude { get; set; } = "509121.0";
        public string Zoom { get; set; } = "2.6";
        public string CoordinateSystem { get; set; } = "EPSG:25833";

        public List<Service> Services { get; set; } = new List<Service>();

        public string LegendUrl { get; set; }

        public MapViewModel()
        {

        }

        public MapViewModel(IBoundingBox boundingBox = null)
        {
            if (boundingBox != null)
            {
                double lat = (boundingBox.MaxY + boundingBox.MinY) / 2.0;
                double lon = (boundingBox.MaxX + boundingBox.MinX) / 2.0;
                double width = boundingBox.MaxX - boundingBox.MinX;
                double height = boundingBox.MaxY - boundingBox.MinY;
                double zoom = 3.0 + 45.0 / ((height > width ? height : width)/10000.0 + 6.0);

                NumberFormatInfo nfi = new NumberFormatInfo
                {
                    NumberDecimalSeparator = "."
                };

                Latitude = lat.ToString(nfi);
                Longitude = lon.ToString(nfi);
                Zoom = zoom.ToString(nfi);
                CoordinateSystem = boundingBox.CoordinateSystem;
            }
        }

        private static readonly Regex _CoordinateSystemPattern = new Regex(@"^EPSG:\d{1,6}\z", RegexOptions.CultureInvariant);

        /// <summary>
        /// Builds a MapViewModel from untrusted client input (query string).
        /// Only the map position (lat/lon/zoom/crs) is accepted, and each value is validated.
        /// Services and LegendUrl are never taken from the client.
        /// </summary>
        public static MapViewModel FromUntrustedJson(string json)
        {
            MapViewModel result = new MapViewModel();

            if (string.IsNullOrWhiteSpace(json) || json.Length > 2000)
            {
                return result;
            }

            JObject input;
            try
            {
                input = JsonConvert.DeserializeObject<JObject>(json, new JsonSerializerSettings
                {
                    TypeNameHandling = TypeNameHandling.None,
                    MaxDepth = 4
                });
            }
            catch (JsonException)
            {
                return result;
            }

            if (input == null)
            {
                return result;
            }

            NumberFormatInfo nfi = new NumberFormatInfo { NumberDecimalSeparator = "." };

            string SafeNumber(string propertyName, string fallback)
            {
                JToken token = input[propertyName];
                string value = token is JValue jValue ? Convert.ToString(jValue.Value, CultureInfo.InvariantCulture) : null;

                return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double number)
                    && !double.IsNaN(number) && !double.IsInfinity(number)
                    ? number.ToString(nfi)
                    : fallback;
            }

            result.Latitude = SafeNumber(nameof(Latitude), result.Latitude);
            result.Longitude = SafeNumber(nameof(Longitude), result.Longitude);
            result.Zoom = SafeNumber(nameof(Zoom), result.Zoom);

            string crs = input[nameof(CoordinateSystem)]?.Type == JTokenType.String
                ? input.Value<string>(nameof(CoordinateSystem))
                : null;
            if (crs != null && _CoordinateSystemPattern.IsMatch(crs))
            {
                result.CoordinateSystem = crs;
            }

            return result;
        }

        public void AddService(string serviceType, string url, string layer, Dictionary<string, string> customParameters = null)
        {
            Services.Add(new Service("", serviceType, url, new List<string> { layer }, customParameters));
        }
        public void AddService(string serviceType, string url, List<string> layers, Dictionary<string, string> customParameters = null)
        {
            Services.Add(new Service("", serviceType, url, layers, customParameters));
        }
    }
}
