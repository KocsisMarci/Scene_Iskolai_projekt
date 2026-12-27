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

        public async Task<bool> CreateXpTransactionAsync(CreateXpTransactionDto dto)
        {
            var transaction = new XpTransaction
            {
                UserId = dto.UserId,
                Amount = dto.Amount,
                Reason = dto.Reason,
                ReferenceId = dto.ReferenceId,
                CreatedAt = DateTime.UtcNow
            };

            _context.XpTransactions.Add(transaction);
            return await _context.SaveChangesAsync() > 0;
        }

        public async Task<bool> UpdateXpTransactionAsync(uint id, UpdateXpTransactionDto dto)
        {
            var existing = await _context.XpTransactions.FirstOrDefaultAsync(x => x.TransactionId == id);
            if (existing == null)
            {
                return false;
            }

            existing.Amount = dto.Amount;
            existing.Reason = dto.Reason;
            existing.ReferenceId = dto.ReferenceId;

            return await _context.SaveChangesAsync() > 0;
        }

        public async Task<bool> DeleteXpTransactionAsync(uint id)
        {
            var existing = await _context.XpTransactions.FirstOrDefaultAsync(x => x.TransactionId == id);
            if (existing == null)
            {
                return false;
            }

            _context.XpTransactions.Remove(existing);
            return await _context.SaveChangesAsync() > 0;
        }
    }
}
