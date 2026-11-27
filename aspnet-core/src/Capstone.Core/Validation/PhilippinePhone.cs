using System;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace Capstone.Validation;

public static class PhilippinePhone
{
    public const string Message = "Enter a Philippine phone number as 0917 123 4567 (mobile) or (083) 552 1234 (landline).";

    private static readonly Regex Mobile = new(@"^09\d{2} \d{3} \d{4}$", RegexOptions.Compiled);
    private static readonly Regex Landline3 = new(@"^\(0[3-9]\d\) \d{3} \d{4}$", RegexOptions.Compiled);
    private static readonly Regex MetroManila = new(@"^\(02\) \d{4} \d{4}$", RegexOptions.Compiled);

    public static bool IsValid(string value) =>
        value != null && (Mobile.IsMatch(value) || Landline3.IsMatch(value) || MetroManila.IsMatch(value));
}

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class PhilippinePhoneAttribute : ValidationAttribute
{
    public PhilippinePhoneAttribute()
        : base(PhilippinePhone.Message)
    {
    }

    public override bool IsValid(object value)
    {
        return value switch
        {
            null => true,
            string text => string.IsNullOrWhiteSpace(text) || PhilippinePhone.IsValid(text.Trim()),
            _ => false,
        };
    }
}
