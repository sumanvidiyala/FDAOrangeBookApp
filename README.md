# FDA Orange Book Search - ASP.NET Core Web Application

A web application for searching and retrieving drug product information from the FDA Orange Book database.

## Features

✅ **Web-based UI** - Clean, responsive interface accessible from any browser  
✅ **Real-time Search** - Search FDA Orange Book by product name  
✅ **Detailed Results** - View all key drug information in a formatted table  
✅ **CSV Export** - Download search results as CSV files  
✅ **Responsive Design** - Works on desktop, tablet, and mobile devices  

## Prerequisites

- [.NET 9.0 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) or higher
- Visual Studio Code with C# extension OR Visual Studio 2022

## Project Structure

```
FDAOrangeBookApp/
├── .vscode/                    # VS Code configuration files
│   ├── launch.json             # Debug configuration
│   ├── tasks.json              # Build and run tasks
│   ├── settings.json           # Workspace settings
│   └── extensions.json         # Recommended extensions
├── Models/
│   └── DrugProduct.cs          # Data model for drug products
├── Services/
│   └── FDAScraperService.cs    # Service for scraping FDA data
├── Pages/
│   ├── Index.cshtml            # Main search page (view)
│   ├── Index.cshtml.cs         # Main search page (code-behind)
│   ├── Error.cshtml            # Error page
│   ├── Error.cshtml.cs         # Error page code-behind
│   ├── Shared/
│   │   └── _Layout.cshtml      # Shared layout template
│   ├── _ViewImports.cshtml     # View imports
│   └── _ViewStart.cshtml       # View start configuration
├── wwwroot/
│   └── css/
│       └── site.css             # Custom CSS styles
├── Properties/
│   └── launchSettings.json     # Development server settings
├── appsettings.json             # Application configuration
├── Program.cs                   # Application entry point
├── .editorconfig               # Code formatting rules
├── .gitignore                  # Git ignore rules
└── FDAOrangeBookApp.csproj     # Project file
```

## Setup Instructions

### Option 1: Using Visual Studio Code (Recommended)

1. **Open the project folder**
   ```bash
   cd FDAOrangeBookApp
   code .
   ```

2. **Install recommended extensions**
   VS Code will prompt you to install the recommended extensions. Click "Install" to get:
   - C# Dev Kit
   - C# 
   - and other helpful extensions

3. **Restore dependencies**
   ```bash
   dotnet restore
   ```

4. **Build the project**
   ```bash
   dotnet build
   ```

5. **Run the application**
   ```bash
   dotnet run
   ```
   
   Or press `F5` in VS Code to start debugging.

6. **Open in browser**
   Navigate to `https://localhost:7066` or `http://localhost:5066`

### VS Code Debug Configuration

The project includes pre-configured debugging setup:
- Press `F5` to start debugging
- Set breakpoints by clicking in the left margin
- Use the Debug Console for interactive debugging
- The browser will automatically open when debugging starts

### Available VS Code Tasks

Press `Ctrl+Shift+P` (or `Cmd+Shift+P` on Mac) and type "Tasks: Run Task" to access:
- **build** - Build the project
- **clean** - Clean build artifacts  
- **restore** - Restore NuGet packages
- **watch** - Run with file watching (auto-reload on changes)
- **publish** - Publish the application

### Option 2: Using Visual Studio 2022
   ```

2. **Restore dependencies**
   ```bash
   dotnet restore
   ```

3. **Build the project**
   ```bash
   dotnet build
   ```

4. **Run the application**
   ```bash
   dotnet run
   ```

5. **Access the application**
   - Open your browser and navigate to: `http://localhost:5000`
   - Or use HTTPS: `https://localhost:5001`

### Option 2: Using Visual Studio 2022

1. Open Visual Studio 2022
2. Click "Open a project or solution"
3. Navigate to `FDAOrangeBookApp.csproj` and open it
4. Press `F5` or click the "Run" button
5. The application will open in your default browser

## Using the Application

### Search for Drug Products

1. Enter a product name in the search box (e.g., "Budesonide", "Lisinopril", "Metformin")
2. Click the **Search** button
3. View the results in the table below

### Export Results

1. After performing a search, click the **Download CSV** button
2. The CSV file will be downloaded with all search results
3. File name format: `ProductName_results_YYYYMMDD_HHMMSS.csv`

## Application Features

### Data Fields Retrieved

Each search result includes:
- **Active Ingredient** - The active pharmaceutical ingredient
- **Proprietary Name** - Brand/trade name
- **Application Number** - FDA application number (clickable in original FDA site)
- **Dosage Form** - Form of medication (tablet, capsule, injection, etc.)
- **Route** - Administration route (oral, topical, etc.)
- **Strength** - Dosage strength
- **RS/RLD Status** - Reference Standard/Reference Listed Drug status
- **Application Holder** - Company/organization holding the application

### UI Components

- **Responsive Design** - Works on all screen sizes
- **Bootstrap 5** - Modern, clean interface
- **Icons** - Bootstrap Icons for enhanced visuals
- **Error Handling** - User-friendly error messages
- **Loading States** - Clear feedback during searches

## Configuration

### Change Port Numbers

Edit `Properties/launchSettings.json`:

```json
"applicationUrl": "https://localhost:5001;http://localhost:5000"
```

### Logging

Logging is configured in `appsettings.json`. To change log levels:

```json
"Logging": {
  "LogLevel": {
    "Default": "Information",
    "Microsoft.AspNetCore": "Warning"
  }
}
```

## Development

### Adding New Features

The application follows the Razor Pages pattern:

1. **Models** - Add data models to `Models/` folder
2. **Services** - Add business logic to `Services/` folder
3. **Pages** - Add new pages to `Pages/` folder
   - `.cshtml` file contains the view (HTML)
   - `.cshtml.cs` file contains the page model (code-behind)

### Modifying the UI

- Edit `Pages/Index.cshtml` for the main search interface
- Edit `Pages/Shared/_Layout.cshtml` for the site-wide layout
- Edit `wwwroot/css/site.css` for custom styles

## Troubleshooting

### Port Already in Use

If you get a port conflict error:
```bash
# Run on a different port
dotnet run --urls "http://localhost:5500"
```

### Missing Dependencies

```bash
# Restore all NuGet packages
dotnet restore

# If HtmlAgilityPack is missing
dotnet add package HtmlAgilityPack
```

### Build Errors

```bash
# Clean and rebuild
dotnet clean
dotnet build
```

## Deployment

### Publish for Production

```bash
# Publish the application
dotnet publish -c Release -o ./publish

# The published files will be in the ./publish folder
```

### Deploy to IIS (Windows)

1. Publish the application (see above)
2. Install the .NET Hosting Bundle on the IIS server
3. Create a new IIS site pointing to the publish folder
4. Configure the application pool to use "No Managed Code"

### Deploy to Linux (with Nginx)

1. Publish the application
2. Copy files to your Linux server
3. Configure Nginx as a reverse proxy
4. Use systemd to run the application as a service

## API Rate Limiting

Be mindful of FDA's servers when performing searches:
- The application makes one request per search
- Consider implementing caching for frequent searches
- Respect FDA's terms of service

## Security Considerations

- The application validates all user input
- HTTPS is enabled by default in production
- Anti-forgery tokens are used on all forms
- No sensitive data is stored

## License

This application is provided as-is for educational and research purposes.

## Support

For issues or questions:
1. Check the troubleshooting section above
2. Review the error logs in the console
3. Ensure your .NET SDK version is 8.0 or higher

## Screenshots

### Main Search Interface
The application provides a clean search interface where users can enter product names and view results in a formatted table.

### CSV Export
Results can be exported to CSV format with a single click, including all retrieved data fields.

---

**Note**: This application scrapes data from the FDA Orange Book website. Always verify critical information against the official FDA Orange Book database.
