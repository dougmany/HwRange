namespace HwMiles
{
    public class HWMilesService
    {
        public readonly HttpClient httpClient;

        public HWMilesService(HttpClient httpClient)
        {
            this.httpClient = httpClient;
        }

        public string GetBaseUrl()
        {
            return httpClient.BaseAddress.ToString();
        }

    }
}
