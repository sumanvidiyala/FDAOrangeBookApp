using FDAOrangeBookApp.Models;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text;

namespace FDAOrangeBookApp.Services
{
    /// <summary>
    /// Service that uses FDA's official openFDA API
    /// Documentation: https://open.fda.gov/apis/drug/
    /// </summary>
    public class FDAAPIService
    {
        // OpenFDA API endpoints
        private const string FDA_API_BASE = "https://api.fda.gov";
        private const string DRUG_PRODUCTS_ENDPOINT = "/drug/drugsfda.json";
        
        private readonly HttpClient _httpClient;
        private readonly ILogger<FDAAPIService> _logger;

        public FDAAPIService(HttpClient httpClient, ILogger<FDAAPIService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
            
            // Set API headers
            _httpClient.DefaultRequestHeaders.Add("User-Agent", "FDAOrangeBookApp/1.0");
            _httpClient.Timeout = TimeSpan.FromSeconds(30);
        }

        public async Task<List<DrugProduct>> SearchProductAsync(string productName)
        {
            try
            {
                _logger.LogInformation("Searching openFDA API for product: {ProductName}", productName);
                
                // Build openFDA API query - try multiple search strategies
                var searchTerms = new[]
                {
                    $"openfda.brand_name:{productName}",
                    $"openfda.generic_name:{productName}",
                    $"openfda.substance_name:{productName}",
                    productName // Simple text search as fallback
                };
                
                List<DrugProduct> allResults = new();
                
                foreach (var searchTerm in searchTerms)
                {
                    var encodedQuery = Uri.EscapeDataString(searchTerm);
                    var url = $"{FDA_API_BASE}{DRUG_PRODUCTS_ENDPOINT}?search={encodedQuery}&limit=20";
                    
                    _logger.LogInformation("openFDA API Request: {Url}", url);
                    
                    var response = await _httpClient.GetAsync(url);
                    
                    // Handle 404 as "no results found" - continue to next search term
                    if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                    {
                        _logger.LogDebug("No matches found for search term: {SearchTerm}", searchTerm);
                        continue;
                    }
                    
                    if (!response.IsSuccessStatusCode)
                    {
                        _logger.LogWarning("openFDA API error for {SearchTerm}: {StatusCode}", searchTerm, response.StatusCode);
                        continue;
                    }
                    
                    var json = await response.Content.ReadAsStringAsync();
                    _logger.LogDebug("openFDA API response: {Json}", json.Substring(0, Math.Min(500, json.Length)));
                    
                    // Parse openFDA API response
                    var apiResponse = JsonSerializer.Deserialize<OpenFDAResponse>(json, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                    if (apiResponse?.Results != null)
                    {
                        foreach (var result in apiResponse.Results)
                        {
                            // Each result can have multiple products
                            if (result.Products != null)
                            {
                                foreach (var product in result.Products)
                                {
                                    var drugProduct = MapApiResultToProduct(result, product);
                                    if (drugProduct != null)
                                    {
                                        allResults.Add(drugProduct);
                                    }
                                }
                            }
                            else
                            {
                                // If no products array, treat the result itself as a product
                                var drugProduct = MapApiResultToProduct(result, null);
                                if (drugProduct != null)
                                {
                                    allResults.Add(drugProduct);
                                }
                            }
                        }
                    }
                }
                
                // Remove duplicates based on application number
                var uniqueResults = allResults
                    .GroupBy(d => d.ApplicationNumber)
                    .Select(g => g.First())
                    .ToList();
                
                _logger.LogInformation("Found {Count} unique results from openFDA API", uniqueResults.Count);
                return uniqueResults;
            }
            catch (HttpRequestException httpEx)
            {
                _logger.LogError(httpEx, "openFDA API request failed");
                throw new InvalidOperationException("openFDA API is currently unavailable or rate limited.", httpEx);
            }
            catch (JsonException jsonEx)
            {
                _logger.LogError(jsonEx, "Failed to parse openFDA API response");
                throw new InvalidOperationException("openFDA API returned invalid data.", jsonEx);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling openFDA API for {ProductName}", productName);
                throw;
            }
        }

        private DrugProduct? MapApiResultToProduct(OpenFDAResult result, OpenFDAProduct? product)
        {
            try
            {
                // Get brand name from multiple possible locations
                var brandName = GetBrandName(result, product);
                var genericName = GetGenericName(result);
                
                _logger.LogDebug("Mapping result - AppNum: {AppNum}, BrandName: {BrandName}, GenericName: {GenericName}", 
                    result.ApplicationNumber, brandName, genericName);
                
                // Use brand name if available, otherwise generic name
                var proprietaryName = !string.IsNullOrEmpty(brandName) ? brandName : genericName;
                
                if (string.IsNullOrEmpty(proprietaryName))
                {
                    _logger.LogDebug("Skipping result with no name - AppNum: {AppNum}", result.ApplicationNumber);
                    return null; // Skip products without names
                }

                return new DrugProduct
                {
                    ActiveIngredient = GetActiveIngredient(result),
                    ProprietaryName = proprietaryName,
                    ApplicationNumber = result.ApplicationNumber ?? "",
                    DosageForm = GetDosageForm(result, product),
                    Route = GetRoute(result, product),
                    Strength = GetStrength(result, product),
                    RsRldStatus = GetReferenceListedDrug(result, product),
                    ApplicationHolder = GetSponsorName(result)
                };
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Failed to map API result to product model");
                return null;
            }
        }

        private string GetBrandName(OpenFDAResult result, OpenFDAProduct? product)
        {
            // Try product-specific brand name first
            if (!string.IsNullOrEmpty(product?.BrandName))
                return product.BrandName;

            // Try openfda brand names
            if (result.OpenFda?.BrandName?.Any() == true)
                return string.Join(", ", result.OpenFda.BrandName.Take(2)); // Take first 2 to avoid too long names

            return "";
        }

        private string GetGenericName(OpenFDAResult result)
        {
            if (result.OpenFda?.GenericName?.Any() == true)
                return string.Join(", ", result.OpenFda.GenericName.Take(2));
            return "";
        }

        private string GetActiveIngredient(OpenFDAResult result)
        {
            if (result.OpenFda?.SubstanceName?.Any() == true)
                return string.Join(", ", result.OpenFda.SubstanceName.Take(3));
            
            if (result.OpenFda?.GenericName?.Any() == true)
                return string.Join(", ", result.OpenFda.GenericName.Take(2));
            
            return "";
        }

        private string GetDosageForm(OpenFDAResult result, OpenFDAProduct? product)
        {
            if (result.OpenFda?.DosageForm?.Any() == true)
                return string.Join(", ", result.OpenFda.DosageForm.Take(2));
            return "";
        }

        private string GetRoute(OpenFDAResult result, OpenFDAProduct? product)
        {
            if (result.OpenFda?.Route?.Any() == true)
                return string.Join(", ", result.OpenFda.Route.Take(2));
            return "";
        }

        private string GetStrength(OpenFDAResult result, OpenFDAProduct? product)
        {
            if (product?.ActiveIngredients?.Any() == true)
            {
                var strengths = product.ActiveIngredients
                    .Where(ai => !string.IsNullOrEmpty(ai.Strength))
                    .Select(ai => ai.Strength)
                    .Take(3);
                return string.Join(", ", strengths);
            }
            return "";
        }

        private string GetReferenceListedDrug(OpenFDAResult result, OpenFDAProduct? product)
        {
            // Check if product has reference_drug field
            if (product?.ReferenceDrug != null)
                return product.ReferenceDrug;
            return "";
        }

        private string GetSponsorName(OpenFDAResult result)
        {
            return result.SponsorName ?? "";
        }

        public string GenerateCsv(List<DrugProduct> products)
        {
            var csv = new StringBuilder();
            csv.AppendLine("Active Ingredient,Proprietary Name,Application Number,Dosage Form,Route,Strength,RS/RLD Status,Application Holder");
            
            foreach (var product in products)
            {
                csv.AppendLine($"\"{EscapeCsv(product.ActiveIngredient)}\",\"{EscapeCsv(product.ProprietaryName)}\"," +
                              $"\"{EscapeCsv(product.ApplicationNumber)}\",\"{EscapeCsv(product.DosageForm)}\"," +
                              $"\"{EscapeCsv(product.Route)}\",\"{EscapeCsv(product.Strength)}\"," +
                              $"\"{EscapeCsv(product.RsRldStatus)}\",\"{EscapeCsv(product.ApplicationHolder)}\"");
            }
            
            return csv.ToString();
        }

        private string EscapeCsv(string value) => value?.Replace("\"", "\"\"") ?? "";
    }

    // OpenFDA API response models
    public class OpenFDAResponse
    {
        public OpenFDAMeta? Meta { get; set; }
        public List<OpenFDAResult>? Results { get; set; }
    }

    public class OpenFDAMeta
    {
        [JsonPropertyName("disclaimer")]
        public string? Disclaimer { get; set; }
        
        [JsonPropertyName("terms")]
        public string? Terms { get; set; }
        
        [JsonPropertyName("license")]
        public string? License { get; set; }
        
        [JsonPropertyName("last_updated")]
        public string? LastUpdated { get; set; }
        
        [JsonPropertyName("results")]
        public OpenFDAResults? Results { get; set; }
    }

    public class OpenFDAResults
    {
        public int Skip { get; set; }
        public int Limit { get; set; }
        public int Total { get; set; }
    }

    public class OpenFDAResult
    {
        [JsonPropertyName("application_number")]
        public string? ApplicationNumber { get; set; }
        
        [JsonPropertyName("sponsor_name")]
        public string? SponsorName { get; set; }
        
        [JsonPropertyName("products")]
        public List<OpenFDAProduct>? Products { get; set; }
        
        [JsonPropertyName("openfda")]
        public OpenFDAInfo? OpenFda { get; set; }
        
        [JsonPropertyName("submissions")]
        public List<OpenFDASubmission>? Submissions { get; set; }
    }

    public class OpenFDAProduct
    {
        [JsonPropertyName("product_number")]
        public string? ProductNumber { get; set; }
        
        [JsonPropertyName("brand_name")]
        public string? BrandName { get; set; }
        
        [JsonPropertyName("active_ingredients")]
        public List<OpenFDAActiveIngredient>? ActiveIngredients { get; set; }
        
        [JsonPropertyName("dosage_form")]
        public string? DosageForm { get; set; }
        
        [JsonPropertyName("route")]
        public string? Route { get; set; }
        
        [JsonPropertyName("marketing_status")]
        public string? MarketingStatus { get; set; }
        
        [JsonPropertyName("reference_drug")]
        public string? ReferenceDrug { get; set; }
    }

    public class OpenFDAActiveIngredient
    {
        public string? Name { get; set; }
        public string? Strength { get; set; }
    }

    public class OpenFDAInfo
    {
        [JsonPropertyName("application_number")]
        public List<string>? ApplicationNumber { get; set; }
        
        [JsonPropertyName("brand_name")]
        public List<string>? BrandName { get; set; }
        
        [JsonPropertyName("generic_name")]
        public List<string>? GenericName { get; set; }
        
        [JsonPropertyName("manufacturer_name")]
        public List<string>? ManufacturerName { get; set; }
        
        [JsonPropertyName("product_ndc")]
        public List<string>? ProductNdc { get; set; }
        
        [JsonPropertyName("product_type")]
        public List<string>? ProductType { get; set; }
        
        [JsonPropertyName("route")]
        public List<string>? Route { get; set; }
        
        [JsonPropertyName("substance_name")]
        public List<string>? SubstanceName { get; set; }
        
        [JsonPropertyName("dosage_form")]
        public List<string>? DosageForm { get; set; }
    }

    public class OpenFDASubmission
    {
        public string? SubmissionType { get; set; }
        public string? SubmissionNumber { get; set; }
        public string? SubmissionStatus { get; set; }
        public string? SubmissionStatusDate { get; set; }
    }
}
