using Abp.Authorization;
using Abp.Runtime.Session;
using Abp.Domain.Repositories;
using Abp.UI;
using Capstone.Authorization;
using Capstone.Authorization.Roles;
using Capstone.Common;
using Capstone.Domain;
using Capstone.Ponds;
using Capstone.Validation;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Capstone.Production;
using System.Linq;
using System.Threading.Tasks;

namespace Capstone.Farms;

public class FarmProfileDto
{
    public string RowVersion { get; set; }

    public string FarmCode { get; set; }
    public string FarmId => LotCodeParts != null && !LotCodeParts.EndsWith("??") ? LotCodeParts : null;

    public bool CanChangeFarmCode { get; set; }

    public DateTime? NextFarmCodeChange { get; set; }

    public string LotCodeParts { get; set; }

    public string LotCodeNote { get; set; }

    [Required, StringLength(FarmProfile.MaxFarmNameLength)]
    public string FarmName { get; set; }

    [Required, StringLength(FarmProfile.MaxAddressLineLength)]
    public string AddressLine1 { get; set; }

    [StringLength(FarmProfile.MaxAddressLineLength)]
    public string AddressLine2 { get; set; }

    [Required, StringLength(FarmProfile.MaxCityLength)]
    public string CityMunicipality { get; set; }

    [Required, StringLength(FarmProfile.MaxProvinceLength)]
    public string Province { get; set; }

    [StringLength(FarmProfile.MaxPostalCodeLength)]
    public string PostalCode { get; set; }

    [Required, StringLength(FarmProfile.MaxCountryLength)]
    public string Country { get; set; }

    [Range(typeof(decimal), "0.01", "100000", ErrorMessage = "Total area must be between 0.01 and 100,000 hectares.")]
    public decimal? TotalAreaHectares { get; set; }

    [Range(-90, 90)]
    public decimal? Latitude { get; set; }

    [Range(-180, 180)]
    public decimal? Longitude { get; set; }

    [StringLength(100)]
    public string ContactName { get; set; }

    [Required(ErrorMessage = "Enter the farm's contact phone; it is printed on tally sheets and dispatch receipts."), StringLength(50), Capstone.Validation.PhilippinePhone]
    public string ContactPhone { get; set; }

    [OptionalEmailAddress, StringLength(256)]
    public string ContactEmail { get; set; }

    public decimal PondAreaHectares { get; set; }

    public string FullAddress { get; set; }
}

[AbpAuthorize(PermissionNames.FarmProfile)]
public class FarmCodeCheckInput
{
    public string Code { get; set; }
}

public class FarmCodeCheckDto
{
    public bool Available { get; set; }

    public string Message { get; set; }
}

public class ChangeFarmCodeInput
{
    [Required, StringLength(FarmCodeChange.MaxCodeLength)]
    public string NewCode { get; set; }
}

public class ChangeFarmCodeResultDto
{
    public string OldCode { get; set; }

    public string FarmCode { get; set; }
}

[AbpAuthorize(PermissionNames.FarmProfile)]
public class FarmProfileAppService : CapstoneAppServiceBase
{
    private readonly IRepository<FarmProfile, int> _profiles;
    private readonly IRepository<Pond, Guid> _ponds;

    public FarmCodeManager FarmCodes { get; set; }
    public Capstone.Harvests.HarvestLotCoder LotCoder { get; set; }

    public FarmProfileAppService(IRepository<FarmProfile, int> profiles, IRepository<Pond, Guid> ponds)
    {
        _profiles = profiles;
        _ponds = ponds;
    }

    public virtual async Task<FarmProfileDto> Get()
    {
        var p = await Farm.GetProfileAsync();
        var tenant = await GetCurrentTenantAsync();
        return new FarmProfileDto
        {
            RowVersion = Production.Concurrency.Encode(p?.RowVersion),
            FarmCode = tenant.TenancyName,
            CanChangeFarmCode = await IsFarmOwnerAsync(),
            NextFarmCodeChange = await FarmCodes.GetNextChangeAllowedAsync(tenant.Id),
            FarmName = string.IsNullOrWhiteSpace(p.FarmName) ? tenant.Name : p.FarmName,
            AddressLine1 = p.AddressLine1,
            AddressLine2 = p.AddressLine2,
            CityMunicipality = p.CityMunicipality,
            Province = p.Province,
            PostalCode = p.PostalCode,
            Country = string.IsNullOrWhiteSpace(p.Country) ? FarmProfile.DefaultCountry : p.Country,
            TotalAreaHectares = p.TotalAreaHectares,
            Latitude = p.Latitude,
            Longitude = p.Longitude,
            ContactName = p.ContactName,
            ContactPhone = p.ContactPhone,
            ContactEmail = p.ContactEmail,
            PondAreaHectares = await GetPondAreaHectaresAsync(),
            FullAddress = p.FormatAddress(),
        }.WithLotCode(p);
    }

    public virtual async Task<string> GiveFarmId()
    {
        if (!await IsFarmOwnerAsync())
        {
            return null;
        }

        var tenant = await GetCurrentTenantAsync();
        var (profile, _) = await LotCoder.EnsureFarmIdentityAsync(tenant.Id);
        if (profile?.LotFarmNumber == null)
        {
            return null;
        }

        try
        {
            await CurrentUnitOfWork.SaveChangesAsync();
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException)
        {
            throw new Abp.UI.UserFriendlyException("Another farm was given the next Farm ID at the same moment. Open Farm profile again.");
        }

        return $"{profile.LotAreaCode}-{profile.LotPlaceCode:00}-{profile.LotFarmNumber:00}";
    }

    private async Task<bool> IsFarmOwnerAsync()
    {
        return AbpSession.UserId.HasValue && await UserManager.IsInRoleAsync(await GetCurrentUserAsync(), StaticRoleNames.Tenants.FarmOwner);
    }

    [AbpAuthorize(PermissionNames.FarmProfile_Edit)]
    public virtual async Task<FarmCodeCheckDto> GetFarmCodeAvailability(FarmCodeCheckInput input)
    {
        var message = await FarmCodes.CheckAvailabilityAsync(AbpSession.GetTenantId(), input.Code);
        return new FarmCodeCheckDto { Available = message == null, Message = message };
    }

    [AbpAuthorize(PermissionNames.FarmProfile_Edit)]
    public virtual async Task<ChangeFarmCodeResultDto> ChangeFarmCode(ChangeFarmCodeInput input)
    {
        if (!await IsFarmOwnerAsync())
        {
            throw new UserFriendlyException("Only the Farm Owner can change the farm code.");
        }

        var user = await GetCurrentUserAsync();
        var change = await FarmCodes.ChangeAsync(AbpSession.GetTenantId(), input.NewCode, user.Id, $"{user.Name} {user.Surname}".Trim());
        return new ChangeFarmCodeResultDto { OldCode = change.OldCode, FarmCode = change.NewCode };
    }

    [AbpAuthorize(PermissionNames.FarmProfile_Edit)]
    public virtual async Task<List<WarningDto>> Update(FarmProfileDto input)
    {
        FarmAddress.Validate(input.PostalCode, input.Country);

        var tenantId = Farm.TenantId;
        var profile = await _profiles.FirstOrDefaultAsync(x => x.Id == tenantId);
        if (profile == null)
        {
            profile = new FarmProfile { Id = tenantId, TenantId = tenantId };
            await _profiles.InsertAsync(profile);
        }
        else
        {
            Production.Concurrency.Check(profile.RowVersion, input.RowVersion);
        }

        profile.FarmName = input.FarmName.Trim();
        profile.AddressLine1 = FarmAddress.Clean(input.AddressLine1);
        profile.AddressLine2 = FarmAddress.Clean(input.AddressLine2);
        profile.CityMunicipality = FarmAddress.Clean(input.CityMunicipality);
        profile.Province = FarmAddress.Clean(input.Province);
        profile.PostalCode = FarmAddress.Clean(input.PostalCode);
        profile.Country = FarmAddress.Clean(input.Country) ?? FarmProfile.DefaultCountry;
        profile.TotalAreaHectares = input.TotalAreaHectares;
        profile.Latitude = input.Latitude;
        profile.Longitude = input.Longitude;
        profile.ContactName = input.ContactName;
        profile.ContactPhone = FarmAddress.Clean(input.ContactPhone);
        profile.ContactEmail = input.ContactEmail;


        var tenant = await GetCurrentTenantAsync();
        tenant.Name = profile.FarmName.Length > 128 ? profile.FarmName[..128] : profile.FarmName;
        await TenantManager.UpdateAsync(tenant);

        var warnings = new List<WarningDto>();
        var pondArea = await GetPondAreaHectaresAsync();
        if (profile.TotalAreaHectares.HasValue && pondArea > profile.TotalAreaHectares.Value)
        {
            warnings.Add(new WarningDto
            {
                Kind = "FarmArea",
                Message = $"The ponds add up to {pondArea:0.##} ha, more than the farm's total area of {profile.TotalAreaHectares.Value:0.##} ha. Check the total area or the pond areas.",
            });
        }

        return warnings;
    }

    private async Task<decimal> GetPondAreaHectaresAsync()
    {
        var m2 = await _ponds.GetAll().Where(p => !p.IsArchived).SumAsync(p => (decimal?)p.AreaM2) ?? 0m;
        return Math.Round(m2 / 10000m, 4);
    }
}

internal static class FarmLotCodeDisplay
{
    public static FarmProfileDto WithLotCode(this FarmProfileDto dto, FarmProfile p)
    {
        if (p.LotFarmNumber.HasValue)
        {
            dto.LotCodeParts = $"{p.LotAreaCode}-{p.LotPlaceCode:00}-{p.LotFarmNumber:00}";
            dto.LotCodeNote = $"Fixed: every harvest lot code of this farm is year-{dto.LotCodeParts}-pond-harvest, e.g. 26-{dto.LotCodeParts}-07-02. Changing the address later does not change it.";
            return dto;
        }

        var place = Capstone.Harvests.LotPlaces.Resolve(p.Province, p.CityMunicipality, p.AddressLine2, out var problem);
        if (place == null)
        {
            dto.LotCodeNote = problem;
            return dto;
        }

        dto.LotCodeParts = $"{place.Value.Area}-{place.Value.Place:00}-??";
        dto.LotCodeNote = "The farm number (??) is given when the Farm Owner opens this page, or with the first harvest lot code. From then on the area, place and farm number stay fixed.";
        return dto;
    }
}
