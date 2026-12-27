using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Scene_WebAPIvegpontok.DTOs;
using Scene_WebAPIvegpontok.Models;

namespace Scene_WebAPIvegpontok.Services
{
    public class EventVendorService
    {
        private readonly SceneContext _context;

        public EventVendorService(SceneContext context)
        {
            _context = context;
        }

        public async Task<List<EventVendorResponseDto>> GetAllEventVendorsAsync()
        {
            return await _context.EventVendors
                .Include(ev => ev.Event)
                .Include(ev => ev.Vendor)
                .Select(ev => new EventVendorResponseDto
                {
                    EventId = ev.EventId,
                    EventName = ev.Event != null ? ev.Event.Name : null,
                    VendorId = ev.VendorId,
                    VendorName = ev.Vendor != null ? ev.Vendor.Name : null,
                    SpotLabel = ev.SpotLabel
                })
                .ToListAsync();
        }

        public async Task<List<EventVendorResponseDto>> GetVendorsByEventIdAsync(uint eventId)
        {
            return await _context.EventVendors
                .Include(ev => ev.Event)
                .Include(ev => ev.Vendor)
                .Where(ev => ev.EventId == eventId)
                .OrderBy(ev => ev.SpotLabel)
                .Select(ev => new EventVendorResponseDto
                {
                    EventId = ev.EventId,
                    EventName = ev.Event != null ? ev.Event.Name : null,
                    VendorId = ev.VendorId,
                    VendorName = ev.Vendor != null ? ev.Vendor.Name : null,
                    SpotLabel = ev.SpotLabel
                })
                .ToListAsync();
        }

        public async Task<EventVendorResponseDto?> GetEventVendorByIdsAsync(uint eventId, uint vendorId)
        {
            return await _context.EventVendors
                .Include(ev => ev.Event)
                .Include(ev => ev.Vendor)
                .Where(ev => ev.EventId == eventId && ev.VendorId == vendorId)
                .Select(ev => new EventVendorResponseDto
                {
                    EventId = ev.EventId,
                    EventName = ev.Event != null ? ev.Event.Name : null,
                    VendorId = ev.VendorId,
                    VendorName = ev.Vendor != null ? ev.Vendor.Name : null,
                    SpotLabel = ev.SpotLabel
                })
                .FirstOrDefaultAsync();
        }

        public async Task<List<EventVendorResponseDto>> GetEventsByVendorIdAsync(uint vendorId)
        {
            return await _context.EventVendors
                .Include(ev => ev.Event)
                .Include(ev => ev.Vendor)
                .Where(ev => ev.VendorId == vendorId)
                .Select(ev => new EventVendorResponseDto
                {
                    EventId = ev.EventId,
                    EventName = ev.Event != null ? ev.Event.Name : null,
                    VendorId = ev.VendorId,
                    VendorName = ev.Vendor != null ? ev.Vendor.Name : null,
                    SpotLabel = ev.SpotLabel
                })
                .ToListAsync();
        }

        public async Task<uint?> GetEventOrganizerIdAsync(uint eventId)
        {
            return await _context.Events
                .Where(e => e.EventId == eventId)
                .Select(e => (uint?)e.OrganizerId)
                .FirstOrDefaultAsync();
        }

        public async Task<(bool Success, string ErrorMessage, bool IsConflict)> CreateEventVendorAsync(CreateEventVendorDto dto)
        {
            // 1. Esemény és árus létezésének ellenőrzése
            bool eventExists = await _context.Events.AnyAsync(e => e.EventId == dto.EventId);
            if (!eventExists)
            {
                return (false, "A megadott esemény nem található.", false);
            }

            bool vendorExists = await _context.Vendors.AnyAsync(v => v.VendorId == dto.VendorId);
            if (!vendorExists)
            {
                return (false, "A megadott árus nem található.", false);
            }

            // 2. Duplikált hozzárendelés megelőzése
            bool alreadyAssigned = await _context.EventVendors
                .AnyAsync(ev => ev.EventId == dto.EventId && ev.VendorId == dto.VendorId);
            if (alreadyAssigned)
            {
                return (false, "Ez az árus már hozzá van rendelve ehhez az eseményhez.", true);
            }

            // 3. Standhely (SpotLabel) ütközésvizsgálat
            if (!string.IsNullOrWhiteSpace(dto.SpotLabel))
            {
                string spot = dto.SpotLabel.Trim().ToLower();
                bool spotTaken = await _context.EventVendors
                    .AnyAsync(ev => ev.EventId == dto.EventId && ev.SpotLabel != null && ev.SpotLabel.ToLower() == spot);
                if (spotTaken)
                {
                    return (false, $"A(z) '{dto.SpotLabel}' standhely már foglalt ezen az eseményen.", true);
                }
            }

            var eventVendor = new EventVendor
            {
                EventId = dto.EventId,
                VendorId = dto.VendorId,
                SpotLabel = dto.SpotLabel?.Trim()
            };

            _context.EventVendors.Add(eventVendor);
            bool saved = await _context.SaveChangesAsync() > 0;
            return (saved, saved ? string.Empty : "Nem sikerült elmenteni a hozzárendelést.", false);
        }

        public async Task<(bool Success, string ErrorMessage, bool IsConflict)> UpdateEventVendorAsync(uint eventId, uint vendorId, UpdateEventVendorDto dto)
        {
            var existing = await _context.EventVendors
                .FirstOrDefaultAsync(ev => ev.EventId == eventId && ev.VendorId == vendorId);

            if (existing == null)
            {
                return (false, $"Nincs hozzárendelés a megadott azonosítókkal ({eventId}, {vendorId}).", false);
            }

            // Standhely (SpotLabel) ütközésvizsgálat más árusokkal az adott eseményen
            if (!string.IsNullOrWhiteSpace(dto.SpotLabel))
            {
                string spot = dto.SpotLabel.Trim().ToLower();
                bool spotTaken = await _context.EventVendors
                    .AnyAsync(ev => ev.EventId == eventId &&
                                    ev.VendorId != vendorId &&
                                    ev.SpotLabel != null &&
                                    ev.SpotLabel.ToLower() == spot);
                if (spotTaken)
                {
                    return (false, $"A(z) '{dto.SpotLabel}' standhely már foglalt egy másik árusnál ezen az eseményen.", true);
                }
            }

            existing.SpotLabel = dto.SpotLabel?.Trim();

            bool saved = await _context.SaveChangesAsync() > 0;
            return (saved, saved ? string.Empty : "Nem sikerült a módosítás.", false);
        }

        public async Task<bool> DeleteEventVendorAsync(uint eventId, uint vendorId)
        {
            var existing = await _context.EventVendors
                .FirstOrDefaultAsync(ev => ev.EventId == eventId && ev.VendorId == vendorId);

            if (existing == null)
            {
                return false;
            }

            _context.EventVendors.Remove(existing);
            return await _context.SaveChangesAsync() > 0;
        }
    }
}
