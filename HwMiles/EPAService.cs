#nullable enable

using System.Net.Http.Json;

namespace HwMiles;

public class EPAService
{
    public HttpClient httpClient { get; }
    private readonly HWMilesService _hwMilesService;
    private List<Vehicle>? _cachedFallback;
    public bool IsUsingCachedData { get; private set; }

    public EPAService(HttpClient httpClient, HWMilesService hwMilesService)
    {
        this.httpClient = httpClient;
        this.httpClient.Timeout = TimeSpan.FromSeconds(4);
        _hwMilesService = hwMilesService;
    }

    private async Task<List<Vehicle>> GetFallbackVehiclesAsync()
    {
        IsUsingCachedData = true;

        if (_cachedFallback == null)
        {
            try
            {
                _cachedFallback = await _hwMilesService.httpClient.GetFromJsonAsync<List<Vehicle>>("evVehicles.json")
                                  ?? new List<Vehicle>();
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Failed to load local evVehicles.json: {ex.Message}");
                _cachedFallback = new List<Vehicle>();
            }
        }
        return _cachedFallback;
    }

    public async Task<List<MenuItem>> GetYearsAsync()
    {
        try
        {
            var res = await httpClient.GetFromJsonAsync<MenuItems>("/ws/rest/vehicle/menu/year?format=json");
            if (res?.MenuItem?.Any() == true)
            {
                IsUsingCachedData = false;
                return res.MenuItem;
            }
        }
        catch { }

        var local = await GetFallbackVehiclesAsync();
        return local.Select(v => v.year.ToString())
                    .Distinct()
                    .OrderByDescending(y => y)
                    .Select(y => new MenuItem { Text = y, Value = y })
                    .ToList();
    }

    public async Task<List<MenuItem>> GetMakesAsync(string year)
    {
        try
        {
            var res = await httpClient.GetFromJsonAsync<MenuItems>($"/ws/rest/vehicle/menu/make?year={year}&format=json");
            if (res?.MenuItem?.Any() == true)
            {
                IsUsingCachedData = false;
                return res.MenuItem;
            }
        }
        catch { }

        var local = await GetFallbackVehiclesAsync();
        return local.Where(v => v.year.ToString() == year)
                    .Select(v => v.make)
                    .Distinct()
                    .OrderBy(m => m)
                    .Select(m => new MenuItem { Text = m, Value = m })
                    .ToList();
    }

    public async Task<List<MenuItem>> GetModelsAsync(string year, string make)
    {
        try
        {
            var res = await httpClient.GetFromJsonAsync<MenuItems>($"/ws/rest/vehicle/menu/model?year={year}&make={Uri.EscapeDataString(make)}&format=json");
            if (res?.MenuItem?.Any() == true)
            {
                IsUsingCachedData = false;
                return res.MenuItem;
            }
        }
        catch { }

        var local = await GetFallbackVehiclesAsync();
        return local.Where(v => v.year.ToString() == year && v.make == make)
                    .Select(v => v.model)
                    .Distinct()
                    .OrderBy(m => m)
                    .Select(m => new MenuItem { Text = m, Value = m })
                    .ToList();
    }

    public async Task<List<MenuItem>> GetOptionsAsync(string year, string make, string model)
    {
        try
        {
            var res = await httpClient.GetFromJsonAsync<MenuItems>($"/ws/rest/vehicle/menu/options?year={year}&make={Uri.EscapeDataString(make)}&model={Uri.EscapeDataString(model)}&format=json");
            if (res?.MenuItem?.Any() == true)
            {
                IsUsingCachedData = false;
                return res.MenuItem;
            }
        }
        catch { }

        var local = await GetFallbackVehiclesAsync();
        return local.Where(v => v.year.ToString() == year && v.make == make && v.model == model)
                    .Select(v =>
                    {
                        var specs = string.Join(", ", new[] { v.drive, v.trany, v.atvType }.Where(s => !string.IsNullOrWhiteSpace(s)));
                        return new MenuItem
                        {
                            Text = string.IsNullOrWhiteSpace(specs) ? v.model : $"{v.model} ({specs})",
                            Value = ((int)v.id).ToString()
                        };
                    })
                    .ToList();
    }

    public async Task<Vehicle?> GetVehicleAsync(int id)
    {
        try
        {
            var res = await httpClient.GetFromJsonAsync<Vehicle>($"ws/rest/vehicle/{id}");
            if (res != null)
            {
                IsUsingCachedData = false;
                return res;
            }
        }
        catch { }

        var local = await GetFallbackVehiclesAsync();
        return local.FirstOrDefault(v => (int)v.id == id);
    }
}
