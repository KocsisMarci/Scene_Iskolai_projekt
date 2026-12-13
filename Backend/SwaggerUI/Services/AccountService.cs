using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Scene_WebAPIvegpontok.DTOs;
using Scene_WebAPIvegpontok.Models;

namespace Scene_WebAPIvegpontok.Services
{
    public class AccountService
    {
        private readonly SceneContext _context;

        public AccountService(SceneContext context)
        {
            _context = context;
        }

        public async Task<List<AccountResponseDto>> GetAllAccountsAsync()
        {
            return await _context.Accounts
                .Select(a => new AccountResponseDto
                {
                    AccountId = a.AccountId,
                    AccountName = a.AccountName,
                    Email = a.Email,
                    DisplayName = a.DisplayName
                })
                .ToListAsync();
        }

        public async Task<AccountResponseDto?> GetAccountByIdAsync(uint id)
        {
            return await _context.Accounts
                .Where(a => a.AccountId == id)
                .Select(a => new AccountResponseDto
                {
                    AccountId = a.AccountId,
                    AccountName = a.AccountName,
                    Email = a.Email,
                    DisplayName = a.DisplayName
                })
                .FirstOrDefaultAsync();
        }

        public async Task<bool> CreateAccountAsync(CreateAccountDto dto)
        {
            var account = new Account
            {
                AccountName = dto.AccountName,
                Email = dto.Email,
                PasswordHash = dto.Password,
                DisplayName = dto.DisplayName
            };

            _context.Accounts.Add(account);
            return await _context.SaveChangesAsync() > 0;
        }

        public async Task<bool> UpdateAccountAsync(uint id, UpdateAccountDto dto)
        {
            var existing = await _context.Accounts.FirstOrDefaultAsync(a => a.AccountId == id);
            if (existing == null) return false;

            existing.AccountName = dto.AccountName;
            existing.Email = dto.Email;
            existing.DisplayName = dto.DisplayName;

            return await _context.SaveChangesAsync() > 0;
        }

        public async Task<bool> DeleteAccountAsync(uint id)
        {
            var existing = await _context.Accounts.FirstOrDefaultAsync(a => a.AccountId == id);
            if (existing == null) return false;

            _context.Accounts.Remove(existing);
            return await _context.SaveChangesAsync() > 0;
        }
    }
}
