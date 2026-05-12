using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace LeaveManagementSystem.Services
{
    public class FirebaseService
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;
        private readonly string _projectId;

        public FirebaseService(IConfiguration configuration)
        {
            _apiKey = configuration["Firebase:WebApiKey"];
            _projectId = configuration["Firebase:ProjectId"];
            _httpClient = new HttpClient();
        }

        // Create user in Firebase Auth
        public async Task<bool> RegisterUserAsync(string email, string password)
        {
            var payload = new
            {
                email = email,
                password = password,
                returnSecureToken = true
            };

            var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync($"https://identitytoolkit.googleapis.com/v1/accounts:signUp?key={_apiKey}", content);

            return response.IsSuccessStatusCode;
        }

        // Save user info to Firestore
        public async Task SaveUserToFirestoreAsync(Dictionary<string, object> user)
        {
            var json = JsonSerializer.Serialize(user);
            var request = new HttpRequestMessage(HttpMethod.Post,
                $"https://firestore.googleapis.com/v1/projects/{_projectId}/databases/(default)/documents/users")
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };

            await _httpClient.SendAsync(request);
        }
    }
}
