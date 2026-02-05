using FDAOrangeBookApp.Models;
using FDAOrangeBookApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text;

namespace FDAOrangeBookApp.Pages
{
    public class IndexModel : PageModel
    {
        private readonly FDAAPIService _apiService;
        private readonly ILogger<IndexModel> _logger;

        public IndexModel(FDAAPIService apiService, ILogger<IndexModel> logger)
        {
            _apiService = apiService;
            _logger = logger;
        }

        [BindProperty]
        public string ProductName { get; set; } = string.Empty;

        public List<DrugProduct> SearchResults { get; set; } = new List<DrugProduct>();
        
        public bool HasSearched { get; set; }
        
        public string? ErrorMessage { get; set; }

        public void OnGet()
        {
            HasSearched = false;
        }

        public async Task<IActionResult> OnPostSearchAsync()
        {
            if (string.IsNullOrWhiteSpace(ProductName))
            {
                ErrorMessage = "Please enter a product name";
                HasSearched = false;
                return Page();
            }

            try
            {
                _logger.LogInformation("Searching openFDA API for: {ProductName}", ProductName);
                
                SearchResults = await _apiService.SearchProductAsync(ProductName);
                HasSearched = true;
                
                if (SearchResults.Count == 0)
                {
                    ErrorMessage = $"No results found for '{ProductName}' in the openFDA database. " +
                                  "Try searching for specific brand names like 'ADVIL', 'TYLENOL', or 'ASPIRIN', or try different spelling variations.";
                }
                else
                {
                    _logger.LogInformation("Found {Count} results from openFDA API", SearchResults.Count);
                }
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("unavailable") || ex.Message.Contains("rate limited"))
            {
                _logger.LogWarning(ex, "openFDA API unavailable or rate limited");
                ErrorMessage = "The openFDA API is currently unavailable or rate limited. This is common with government APIs. Please try again in a few minutes.";
                HasSearched = true;
            }
            catch (HttpRequestException ex)
            {
                _logger.LogWarning(ex, "HTTP error accessing openFDA API");
                ErrorMessage = "Unable to connect to the openFDA API. Please check your internet connection and try again.";
                HasSearched = true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during openFDA API search");
                ErrorMessage = "An unexpected error occurred while searching. Please try again.";
                HasSearched = true;
            }

            return Page();
        }

        public async Task<IActionResult> OnPostDownloadCsvAsync()
        {
            if (string.IsNullOrWhiteSpace(ProductName))
            {
                return Page();
            }

            try
            {
                // Get the results from openFDA API
                var results = await _apiService.SearchProductAsync(ProductName);
                var csv = _apiService.GenerateCsv(results);
                
                var fileName = $"{ProductName.Replace(" ", "_")}_openFDA_results_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
                var bytes = Encoding.UTF8.GetBytes(csv);
                
                return File(bytes, "text/csv", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating CSV from openFDA API");
                ErrorMessage = "An error occurred while generating the CSV file from openFDA API.";
                return Page();
            }
        }
    }
}
