using InventoryApplication.Application.DTOs.Companies;
using InventoryApplication.Application.DTOs.Customers;
using InventoryApplication.Application.Validators.Companies;
using InventoryApplication.Application.Validators.Customers;
using Xunit;

namespace InventoryApplication.Tests.Validators;

public class CustomerAndCompanyValidatorTests
{
    private readonly CreateCustomerValidator _customerValidator = new();
    private readonly CreateCompanyValidator _companyValidator = new();

    [Fact]
    public void CreateCustomer_ValidWithPhoneNumber_ShouldPass()
    {
        var dto = new CreateCustomerDto
        {
            Name = "علی محمدی",
            PhoneNumber = "+98-912-1234567",
            Email = "ali@example.com",
            CompanyId = 1
        };

        var result = _customerValidator.Validate(dto);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void CreateCustomer_MissingPhoneNumber_ShouldFail()
    {
        var dto = new CreateCustomerDto
        {
            Name = "علی محمدی",
            PhoneNumber = "   "
        };

        var result = _customerValidator.Validate(dto);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void CreateCompany_ValidFields_ShouldPass()
    {
        var dto = new CreateCompanyDto
        {
            Name = "شرکت سازه‌گستر پارس",
            PhoneNumber = "021-88776655",
            NationalId = "10101234567",
            EconomicCode = "411123456789"
        };

        var result = _companyValidator.Validate(dto);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void CreateCompany_InvalidEmail_ShouldFail()
    {
        var dto = new CreateCompanyDto
        {
            Name = "شرکت تست",
            Email = "not-an-email"
        };

        var result = _companyValidator.Validate(dto);

        Assert.False(result.IsValid);
    }
}
