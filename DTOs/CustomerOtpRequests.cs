using System.ComponentModel.DataAnnotations;

namespace Whisk_Bliss.DTOs;

public class CreateCustomerRequest
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = "";

    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = "";

    [Required, StringLength(30, MinimumLength = 6)]
    public string PhoneNo { get; set; } = "";
}

public class RequestCustomerOtp
{
    [Required]
    public string PhoneNo { get; set; } = "";
}

public class VerifyCustomerOtp
{
    [Required]
    public string PhoneNo { get; set; } = "";

    [Required, StringLength(6, MinimumLength = 6)]
    public string Code { get; set; } = "";
}

public class UpdateCustomerProfileRequest
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = "";
}
