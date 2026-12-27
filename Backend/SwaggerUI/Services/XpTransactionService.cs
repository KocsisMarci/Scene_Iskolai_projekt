using Microsoft.EntityFrameworkCore;
using Scene_WebAPIvegpontok.DTOs;
using Scene_WebAPIvegpontok.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static Scene_WebAPIvegpontok.DTOs.XpTransactionDtos;

namespace Scene_WebAPIvegpontok.Services
{
    public class XpTransactionService
    {
        private readonly SceneContext _context;

        public XpTransactionService(SceneContext context)
        {
            _context = context;
        }

        public async Task<List<XpTransactionResponseDto>> GetAllXpTransactionsAsync()
        {
            return await _context.XpTransactions
                .Include(x => x.User)
                .OrderByDescending(x => x.CreatedAt)
                .Select(x => new XpTransactionResponseDto
                {
                    TransactionId = x.TransactionId,
                    UserId = x.UserId,
                    Username = x.User != null ? x.User.Username : null,
                    Amount = x.Amount,
                    Reason = x.Reason,
                    ReferenceId = x.ReferenceId,
                    CreatedAt = x.CreatedAt
                })
                .ToListAsync();
        }

        public async Task<List<XpTransactionResponseDto>> GetXpTransactionsByUserIdAsync(uint userId)
        {
            return await _context.XpTransactions
                .Include(x => x.User)
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.CreatedAt)
                .Select(x => new XpTransactionResponseDto
                {
                    TransactionId = x.TransactionId,
                    UserId = x.UserId,
                    Username = x.User != null ? x.User.Username : null,
                    Amount = x.Amount,
                    Reason = x.Reason,
                    ReferenceId = x.ReferenceId,
                    CreatedAt = x.CreatedAt
                })
                .ToListAsync();
        }

        public async Task<XpTransactionResponseDto?> GetXpTransactionByIdAsync(uint id)
        {
            return await _context.XpTransactions
                .Include(x => x.User)
                .Where(x => x.TransactionId == id)
                .Select(x => new XpTransactionResponseDto
                {
                    TransactionId = x.TransactionId,
                    UserId = x.UserId,
                    Username = x.User != null ? x.User.Username : null,
                    Amount = x.Amount,
                    Reason = x.Reason,
                    ReferenceId = x.ReferenceId,
                    CreatedAt = x.CreatedAt
                })
                .FirstOrDefaultAsync();
        }

        public async Task<(bool Success, string ErrorMessage, bool IsNotFound)> CreateXpTransactionAsync(CreateXpTransactionDto dto)
        {
            if (dto.Amount == 0)
            {
                return (false, "Az XP összeg (Amount) nem lehet 0.", false);
            }

            if (string.IsNullOrWhiteSpace(dto.Reason))
            {
                return (false, "Az XP tranzakció okának (Reason) megadása kötelező.", false);
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == dto.UserId);
            if (user == null)
            {
                return (false, "A megadott felhasználó nem található.", true);
            }

            var now = DateTime.UtcNow;
            var transaction = new XpTransaction
            {
                UserId = dto.UserId,
                Amount = dto.Amount,
                Reason = dto.Reason.Trim(),
                ReferenceId = dto.ReferenceId,
                CreatedAt = now
            };

            // User XP egyenleg szinkronizálása (0 alá nem mehet)
            long updatedXp = (long)user.CurrentXP + dto.Amount;
            user.CurrentXP = (uint)Math.Max(0, updatedXp);
            user.UpdatedAt = now;

            _context.XpTransactions.Add(transaction);
            bool saved = await _context.SaveChangesAsync() > 0;
            return (saved, saved ? string.Empty : "Nem sikerült elmenteni az XP tranzakciót.", false);
        }

        public async Task<(bool Success, string ErrorMessage, bool IsNotFound)> UpdateXpTransactionAsync(uint id, UpdateXpTransactionDto dto)
        {
            if (dto.Amount == 0)
            {
                return (false, "Az XP összeg (Amount) nem lehet 0.", false);
            }

            if (string.IsNullOrWhiteSpace(dto.Reason))
            {
                return (false, "Az XP tranzakció okának (Reason) megadása kötelező.", false);
            }

            var existing = await _context.XpTransactions
                .Include(x => x.User)
                .FirstOrDefaultAsync(x => x.TransactionId == id);

            if (existing == null)
            {
                return (false, $"Nincs XP tranzakció a megadott azonosítóval: {id}", true);
            }

            // Különbözet jóváírása/levonása a User.CurrentXP mezőn
            if (existing.User != null)
            {
                long delta = (long)dto.Amount - existing.Amount;
                long updatedXp = (long)existing.User.CurrentXP + delta;
                existing.User.CurrentXP = (uint)Math.Max(0, updatedXp);
                existing.User.UpdatedAt = DateTime.UtcNow;
            }

            existing.Amount = dto.Amount;
            existing.Reason = dto.Reason.Trim();
            existing.ReferenceId = dto.ReferenceId;

            bool saved = await _context.SaveChangesAsync() > 0;
            return (saved, saved ? string.Empty : "Nem sikerült a módosítás.", false);
        }

        public async Task<bool> DeleteXpTransactionAsync(uint id)
        {
            var existing = await _context.XpTransactions
                .Include(x => x.User)
                .FirstOrDefaultAsync(x => x.TransactionId == id);

            if (existing == null)
            {
                return false;
            }

            // Tranzakció hatásának visszavonása a User.CurrentXP mezőn
            if (existing.User != null)
            {
                long updatedXp = (long)existing.User.CurrentXP - existing.Amount;
                existing.User.CurrentXP = (uint)Math.Max(0, updatedXp);
                existing.User.UpdatedAt = DateTime.UtcNow;
            }

            _context.XpTransactions.Remove(existing);
            return await _context.SaveChangesAsync() > 0;
        }
    }
}
