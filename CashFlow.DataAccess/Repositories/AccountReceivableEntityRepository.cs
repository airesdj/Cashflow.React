using CashFlow.Core.DTO;
using CashFlow.DataAccess.Entities;
using CashFlow.DataAccess.Repositories.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CashFlow.DataAccess.Repositories
{
    public class AccountReceivableEntityRepository : BaseRepository
    {
        private readonly Context _context;
        public AccountReceivableEntityRepository(Context context, ILogger<BaseRepository> logger) : base(logger)
        {
            _context = context;
        }

        protected override void Dispose(bool disposing)
            => base.Dispose(disposing);

        public async Task<AccountReceivableDTO> GetAccount(long oid)
        {
            try
            {
                var account = await _context.accountsreceivable.AsNoTracking().FirstOrDefaultAsync(x => x.OID == oid);
                return mapperFactory.getMapper().Map<AccountReceivableDTO>(account);
            }
            catch (Exception ex)
            {
                Log.Error(ex);
                return null!;
            }
        }

        public async Task<List<AccountReceivableDTO>> GetAccountList(long acccoundoid, long revenueoid, DateTime start, DateTime end)
        {
            try
            {
                AccountReceivableEntity[] accounts;

                if (revenueoid == 0)
                {
                    accounts = await _context.accountsreceivable.AsNoTracking()
                                           .Where(x => x.AccountOID == acccoundoid && x.DueDate.Date >= start && x.DueDate.Date <= end)
                                           .ToArrayAsync();
                }
                else
                {
                    accounts = await _context.accountsreceivable.AsNoTracking()
                                           .Where(x => x.AccountOID == acccoundoid && x.RevenueTypeOID == revenueoid && x.DueDate.Date >= start && x.DueDate.Date <= end)
                                           .ToArrayAsync();
                }

                var mapper = mapperFactory.getMapper();
                return accounts
                    .Select(item => mapper.Map<AccountReceivableDTO>(item))
                    .OrderBy(x => x.DueDate)
                    .ThenBy(x => x.Payday)
                    .ToList();
            }
            catch (Exception ex)
            {
                Log.Error(ex);
                return null!;
            }
        }

        public async Task<string[]> GetDescriptionList(long acccoundoid)
        {
            try
            {
                var descriptions = await _context.accountsreceivable.AsNoTracking()
                                            .Where(x => x.AccountOID == acccoundoid && x.Description != null)
                                            .Select(x => x.Description)
                                            .ToArrayAsync();

                return descriptions
                        .Where(x => !string.IsNullOrWhiteSpace(x))
                        .Select(x => x!.Trim())
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(x => x)
                        .ToArray();
            }
            catch (Exception ex)
            {
                Log.Error(ex);
                return null!;
            }
        }


        public async Task<long> Add(AccountReceivableDTO model, string type = "")
        {
            try
            {
                long id = 0;
                AccountReceivableEntity item = new AccountReceivableEntity
                {
                    AccountOID = model.AccountOID,
                    DueDate = model.DueDate,
                    Description = model.Description,
                    RevenueTypeOID = model.RevenueTypeOID,
                    Payday = model.Payday,
                    AccountValue = model.AccountValue,
                    CreatedBy = model.CreatedBy,
                    CreatedDate = model.CreatedDate
                };

                _context.accountsreceivable.Add(item);

                if (model.AccountOID == 1 && model.RevenueTypeOID == 27)
                {
                    _context.accountspayable.Add(new AccountPayableEntity()
                    {
                        AccountOID = 8, //transfer to ING account
                        ExpenseTypeOID = 12, //money transfer oid
                        Description = "Transfer for Aires Payment",
                        DueDate = DateTime.Now,
                        CreatedBy = model.CreatedBy,
                        CreatedDate = DateTime.Now,
                        AccountValue = model.AccountValue,
                        Payday = model.Payday
                    });
                }

                if (model.SuperWithLaunch > 0)
                {
                    DateTime now = DateTime.Now;

                    int daysUntilWednesday = ((int)DayOfWeek.Wednesday - (int)now.DayOfWeek + 7) % 7;

                    if (daysUntilWednesday == 0) daysUntilWednesday = 7;

                    DateTime nextWednesday = now.AddDays(daysUntilWednesday);

                    _context.accountsreceivable.Add(new AccountReceivableEntity()
                    {
                        AccountOID = 6, //create super to SMSF account
                        RevenueTypeOID = model.RevenueTypeOID == 12 ? 25 : 21, //Aires super or Marys super
                        Description = null,
                        DueDate = nextWednesday.Date,
                        CreatedBy = model.CreatedBy,
                        CreatedDate = DateTime.Now,
                        AccountValue = model.SuperWithLaunch,
                        Payday = null
                    });
                }

                await _context.SaveChangesAsync();
                id = item.OID;

                return id;
            }
            catch (Exception ex)
            {
                Log.Error(ex);
                return 0;
            }
        }

        public async Task<bool> Delete(long oid)
        {
            try
            {
                var deleted = await _context.accountsreceivable
                                    .Where(a => a.OID == oid)
                                    .ExecuteDeleteAsync();

                return deleted > 0 ? true : false;
            }
            catch (Exception ex)
            {
                Log.Error(ex);
                return false;
            }
        }

        public async Task<bool> Update(AccountReceivableDTO model)
        {
            try
            {
                bool ret = false;

                var account = await _context.accountsreceivable.FirstOrDefaultAsync(x => x.OID == model.OID);
                if (account != null)
                {
                    account.AccountOID = model.AccountOID;
                    account.DueDate = model.DueDate;
                    account.Description = model.Description;
                    account.RevenueTypeOID = model.RevenueTypeOID;
                    account.Payday = model.Payday;
                    account.AccountValue = model.AccountValue;
                    account.UpdatedBy = model.UpdatedBy;
                    account.UpdatedDate = model.UpdatedDate;

                    await _context.SaveChangesAsync();

                    ret = true;
                }
                else
                    Log.Error("Account NOT found.");

                return ret;
            }
            catch (Exception ex)
            {
                Log.Error(ex);
                return false;
            }
        }
    }
}
