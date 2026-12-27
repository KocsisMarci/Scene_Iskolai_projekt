using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Mail;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Scene_WebAPIvegpontok.DTOs;
using Scene_WebAPIvegpontok.Models;

namespace Scene_WebAPIvegpontok.Services
{
    public class VendorService
    {
        private readonly SceneContext _context;

        public VendorService(SceneContext context)
        {
            _context = context;
        }

        public async Task<List<VendorResponseDto>> GetAllVendorsAsync()
        {
            return await _context.Vendors
                .OrderBy(v => v.Name)
                .Select(v => new VendorResponseDto
                {
                    VendorId = v.VendorId,
                    Name = v.Name,
                    VendorType = v.VendorType,
                    Description = v.Description,
                    ContactEmail = v.ContactEmail,
                    ContactPhone = v.ContactPhone,
                    ImageUrl = v.ImageUrl
                })
                .ToListAsync();
        }

        public async Task<List<VendorResponseDto>> GetVendorsByTypeAsync(string vendorType)
        {
            string normalizedType = vendorType.Trim().ToLower();

            return await _context.Vendors
                .Where(v => v.VendorType != null && v.VendorType.ToLower() == normalizedType)
                .OrderBy(v => v.Name)
                .Select(v => new VendorResponseDto
                {
                    VendorId = v.VendorId,
                    Name = v.Name,
                    VendorType = v.VendorType,
                    Description = v.Description,
                    ContactEmail = v.ContactEmail,
                    ContactPhone = v.ContactPhone,
                    ImageUrl = v.ImageUrl
                })
                .ToListAsync();
        }

        public async Task<List<VendorResponseDto>> SearchVendorsAsync(string query)
        {
            string normalizedQuery = query.Trim().ToLower();

            return await _context.Vendors
                .Where(v =>
                    v.Name.ToLower().Contains(normalizedQuery) ||
                    (v.Description != null && v.Description.ToLower().Contains(normalizedQuery)))
                .OrderBy(v => v.Name)
                .Select(v => new VendorResponseDto
                {
                    VendorId = v.VendorId,
                    Name = v.Name,
                    VendorType = v.VendorType,
                    Description = v.Description,
                    ContactEmail = v.ContactEmail,
                    ContactPhone = v.ContactPhone,
                    ImageUrl = v.ImageUrl
                })
                .ToListAsync();
        }

        public async Task<VendorResponseDto?> GetVendorByIdAsync(uint id)
        {
            return await _context.Vendors
                .Where(v => v.VendorId == id)
                .Select(v => new VendorResponseDto
                {
                    VendorId = v.VendorId,
                    Name = v.Name,
                    VendorType = v.VendorType,
                    Description = v.Description,
                    ContactEmail = v.ContactEmail,
                    ContactPhone = v.ContactPhone,
                    ImageUrl = v.ImageUrl
                })
                .FirstOrDefaultAsync();
        }

        public async Task<(bool Success, string ErrorMessage, bool IsConflict)> CreateVendorAsync(CreateVendorDto dto)
        {
            // 1. Kötelező mezők ellenőrzése
            if (string.IsNullOrWhiteSpace(dto.Name))
            {
                return (false, "Az árus nevének megadása kötelező.", false);
            }

            if (string.IsNullOrWhiteSpace(dto.VendorType))
            {
                return (false, "Az árus típusának megadása kötelező.", false);
            }

            // 2. E-mail formátum ellenőrzése (ha meg van adva)
            if (!string.IsNullOrWhiteSpace(dto.ContactEmail) && !MailAddress.TryCreate(dto.ContactEmail.Trim(), out _))
            {
                return (false, "A megadott kapcsolattartási e-mail cím formátuma érvénytelen.", false);
            }

            // 3. Duplikált árusnév ellenőrzése
            string normalizedName = dto.Name.Trim().ToLower();
            bool nameExists = await _context.Vendors.AnyAsync(v => v.Name.ToLower() == normalizedName);
            if (nameExists)
            {
                return (false, "Már létezik árus ezzel a névvel.", true);
            }

            var vendor = new Vendor
            {
                Name = dto.Name.Trim(),
                VendorType = dto.VendorType.Trim(),
                Description = dto.Description?.Trim(),
                ContactEmail = dto.ContactEmail?.Trim(),
                ContactPhone = dto.ContactPhone?.Trim(),
                ImageUrl = dto.ImageUrl?.Trim()
            };

            _context.Vendors.Add(vendor);
            bool saved = await _context.SaveChangesAsync() > 0;
            return (saved, saved ? string.Empty : "Nem sikerült elmenteni az árus adatait.", false);
        }

        public async Task<(bool Success, string ErrorMessage, bool IsNotFound, bool IsConflict)> UpdateVendorAsync(uint id, UpdateVendorDto dto)
        {
            var existing = await _context.Vendors.FirstOrDefaultAsync(v => v.VendorId == id);
            if (existing == null)
            {
                return (false, $"Nincs árus a megadott azonosítóval: {id}", true, false);
            }

            if (string.IsNullOrWhiteSpace(dto.Name))
            {
                return (false, "Az árus nevének megadása kötelező.", false, false);
            }

            if (string.IsNullOrWhiteSpace(dto.VendorType))
            {
                return (false, "Az árus típusának megadása kötelező.", false, false);
            }

            if (!string.IsNullOrWhiteSpace(dto.ContactEmail) && !MailAddress.TryCreate(dto.ContactEmail.Trim(), out _))
            {
                return (false, "A megadott kapcsolattartási e-mail cím formátuma érvénytelen.", false, false);
            }

            // Duplikált árusnév ellenőrzése (saját magát kizárva)
            string normalizedName = dto.Name.Trim().ToLower();
            bool nameTaken = await _context.Vendors
                .AnyAsync(v => v.VendorId != id && v.Name.ToLower() == normalizedName);
            if (nameTaken)
            {
                return (false, "Már létezik másik árus ezzel a névvel.", false, true);
            }

            existing.Name = dto.Name.Trim();
            existing.VendorType = dto.VendorType.Trim();
            existing.Description = dto.Description?.Trim();
            existing.ContactEmail = dto.ContactEmail?.Trim();
            existing.ContactPhone = dto.ContactPhone?.Trim();
            existing.ImageUrl = dto.ImageUrl?.Trim();

            bool saved = await _context.SaveChangesAsync() > 0;
            return (saved, saved ? string.Empty : "Nem sikerült a módosítás.", false, false);
        }

        public async Task<(bool Success, string ErrorMessage, bool IsNotFound, bool IsConflict)> DeleteVendorAsync(uint id)
        {
            var existing = await _context.Vendors.FirstOrDefaultAsync(v => v.VendorId == id);
            if (existing == null)
            {
                return (false, $"Nincs árus a megadott azonosítóval: {id}", true, false);
            }

            // Biztonságos törlés: van-e hozzárendelve eseményhez?
            bool isAssignedToEvent = await _context.EventVendors.AnyAsync(ev => ev.VendorId == id);
            if (isAssignedToEvent)
            {
                return (false, "Az árus nem törölhető, mert jelenleg hozzá van rendelve egy vagy több eseményhez.", false, true);
            }

            _context.Vendors.Remove(existing);
            bool saved = await _context.SaveChangesAsync() > 0;
            return (saved, saved ? string.Empty : "Nem sikerült az árus törlése.", false, false);
        }
    }
}
