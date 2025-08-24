using System.Runtime.Serialization;
using System.Text.Json.Serialization;

namespace SmartCitySurveillance.Shared;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum UserRole
{
    [EnumMember(Value = nameof(Operator))]
    Operator,

    [EnumMember(Value = nameof(SecurityGuard))]
    SecurityGuard
}

public static class AppClaims
{
    public const string StaffId = nameof(StaffId);
    public const string StaffNo = nameof(StaffNo);
    public const string StaffName = nameof(StaffName);
}

public static class AppPolicies
{
    public const string CanViewCameraStream = nameof(CanViewCameraStream);
}

public enum EmailProvider { 
    AWS
}
