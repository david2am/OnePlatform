using Microsoft.EntityFrameworkCore;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Payments.Application;
using OnePlatform.Clearing.Payments.Domain.Entities;
using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using OnePlatform.Clearing.Infrastructure.Persistence.SqlServer;
using Microsoft.Data.SqlClient;
using OnePlatform.Clearing.Payments.Application.Exceptions;

namespace OnePlatform.Clearing.Payments.Infrastructure.Persistence.SqlServer;

internal class PaymentRepository : IPaymentRepository
{
  private readonly ClearingDbContext _context;

  public PaymentRepository(ClearingDbContext context)
  {
    _context = context;
  }

  public async Task AddAsync(
    Payment payment,
    CancellationToken ct
  ) => await _context.Payments.AddAsync(payment, ct);

  public async Task<Payment?> GetByIdAsync(
    PaymentId id,
    CancellationToken ct
  ) =>
    await _context.Payments
        .Include(p => p.ValidationResults)
        .Include(p => p.StatusEvents)
        .FirstOrDefaultAsync(p => p.Id == id, ct);
        // TODO: add this validation later: && p.InstitutionId == callerInstitutionId

  public async Task<bool> ExistsAsync(
    InstitutionId institutionId,
    MessageId messageId,
    CancellationToken ct
  )
  {
    try
    {
      return await _context.Payments
        .AnyAsync(
              p => p.SenderInstitutionId == institutionId
                  && p.MessageId == messageId,
              ct
          );
    }
    catch (SqlException ex) when (!ct.IsCancellationRequested)
    {
        throw new PaymentDependencyUnavailableException(
          "The payment persistence dependency is unavailable.",
          ex);
    }
  }
}