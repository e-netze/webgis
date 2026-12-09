using System;
using System.Collections.Generic;

using Newtonsoft.Json;

namespace E.Standard.WebGIS.Core.Models;

public class PortalInfoDTO
{
    [JsonIgnore]
    [System.Text.Json.Serialization.JsonIgnore]
    public Version PortalVersion
    {
        get; set;
    }

    [JsonProperty(PropertyName = "version")]
    [System.Text.Json.Serialization.JsonPropertyName("version")]
    public string Version
    {
        get
        {
            return PortalVersion != null ? PortalVersion.ToString() : "0.0";
        }
        set
        {
            try
            {
                this.PortalVersion = new Version(value);
            }
            catch { this.PortalVersion = null; }
        }
    }

    [JsonProperty(PropertyName = "api-url")]
    [System.Text.Json.Serialization.JsonPropertyName("api-url")]
    public string ApiUrl { get; set; }

    [JsonProperty(PropertyName = "api-info")]
    [System.Text.Json.Serialization.JsonPropertyName("api-info")]
    public ApiInfoDTO ApiInfo { get; set; }

    public string CacheType { get; set; }
    public string CacheAsideType { get; set; }

    // Hashes are only exposed to authorized callers (token), see HideHashes()
    [JsonProperty(PropertyName = "cc_hash", NullValueHandling = NullValueHandling.Ignore)]
    [System.Text.Json.Serialization.JsonPropertyName("cc_hash")]
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string CryptoCompatibilityHash { get; set; }

    [JsonProperty(PropertyName = "c_is_compabile")]
    [System.Text.Json.Serialization.JsonPropertyName("c_is_compabile")]
    public bool CryptoIsCompatible { get; set; }

    [JsonProperty(PropertyName = "rk_hash", NullValueHandling = NullValueHandling.Ignore)]
    [System.Text.Json.Serialization.JsonPropertyName("rk_hash")]
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string RotationKeysHash { get; set; }

    [JsonProperty(PropertyName = "rk_is_compatible")]
    [System.Text.Json.Serialization.JsonPropertyName("rk_is_compatible")]
    public bool RotationKeysAreCompatible { get; set; }

    public void EvaluateCompatibility()
    {
        this.CryptoIsCompatible = this.CryptoCompatibilityHash == this.ApiInfo?.CryptoCompatibilityHash;
        this.RotationKeysAreCompatible = (this.RotationKeysHash ?? "") == (this.ApiInfo?.RotationKeysHash ?? "");
    }

    public void HideHashes()
    {
        this.CryptoCompatibilityHash = this.RotationKeysHash = null;
        this.ApiInfo?.HideHashes();
    }

    [JsonProperty(PropertyName = "headers", NullValueHandling = NullValueHandling.Ignore)]
    [System.Text.Json.Serialization.JsonPropertyName("headers")]
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, string> Headers { get; set; }
}
