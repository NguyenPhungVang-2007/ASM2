using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public class ApiClient : MonoBehaviour
{
    [SerializeField] private string baseUrl = "http://localhost:5254";

    private string token = string.Empty;

    public string BaseUrl => baseUrl;
    public bool HasToken => !string.IsNullOrEmpty(token);

    public void SetToken(string newToken)
    {
        token = string.IsNullOrEmpty(newToken) ? string.Empty : newToken;
    }

    public void ClearToken()
    {
        token = string.Empty;
    }

    public IEnumerator Get(string path, Action<long, string, string> onCompleted)
    {
        yield return SendRequest(path, UnityWebRequest.kHttpVerbGET, null, onCompleted);
    }

    public IEnumerator Post(string path, string jsonBody, Action<long, string, string> onCompleted)
    {
        yield return SendRequest(path, UnityWebRequest.kHttpVerbPOST, jsonBody, onCompleted);
    }

    private IEnumerator SendRequest(string path, string method, string jsonBody, Action<long, string, string> onCompleted)
    {
        string url = BuildUrl(path);
        using (UnityWebRequest request = CreateRequest(url, method, jsonBody))
        {
            request.timeout = 10;
            if (!string.IsNullOrEmpty(token))
            {
                request.SetRequestHeader("Authorization", "Bearer " + token);
            }

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.ConnectionError || request.result == UnityWebRequest.Result.DataProcessingError)
            {
                onCompleted?.Invoke(0, null, "Không kết nối được máy chủ API. Hãy kiểm tra BE đã chạy chưa.");
                yield break;
            }

            long statusCode = request.responseCode;
            string responseText = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;

            if (request.result == UnityWebRequest.Result.Success)
            {
                onCompleted?.Invoke(statusCode, responseText, null);
                yield break;
            }

            string message = ExtractErrorMessage(responseText, statusCode);
            onCompleted?.Invoke(statusCode, responseText, message);
        }
    }

    private UnityWebRequest CreateRequest(string url, string method, string jsonBody)
    {
        if (string.Equals(method, UnityWebRequest.kHttpVerbPOST, StringComparison.OrdinalIgnoreCase))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(string.IsNullOrEmpty(jsonBody) ? "{}" : jsonBody);
            UnityWebRequest request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            return request;
        }

        UnityWebRequest getRequest = UnityWebRequest.Get(url);
        getRequest.downloadHandler = new DownloadHandlerBuffer();
        return getRequest;
    }

    private string BuildUrl(string path)
    {
        string normalizedBase = (baseUrl ?? string.Empty).Trim().TrimEnd('/');
        string normalizedPath = string.IsNullOrEmpty(path) ? string.Empty : path.Trim();
        if (!normalizedPath.StartsWith("/", StringComparison.Ordinal))
        {
            normalizedPath = "/" + normalizedPath;
        }

        return normalizedBase + normalizedPath;
    }

    private string ExtractErrorMessage(string responseText, long statusCode)
    {
        if (!string.IsNullOrWhiteSpace(responseText))
        {
            try
            {
                ErrorDto error = JsonUtility.FromJson<ErrorDto>(responseText);
                if (error != null && !string.IsNullOrWhiteSpace(error.message))
                {
                    return error.message;
                }
            }
            catch
            {
            }
        }

        return "Lỗi " + statusCode;
    }
}
