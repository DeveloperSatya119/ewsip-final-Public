using ewsip.application.Common;
using ewsip.application.DTOs;
using ewsip.application.Interfaces;
using ewsip.domain.Entities;
using ewsip.infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ewsip.infrastructure.Services;

public class PaymentTypeService : IPaymentTypeService
{
    private readonly ApplicationDbContext _context;
    public PaymentTypeService(ApplicationDbContext context) { _context = context; }

    public async Task<IReadOnlyList<PaymentTypeDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await _context.PaymentTypes.AsNoTracking().OrderBy(x => x.Name)
            .Select(x => new PaymentTypeDto { Id = x.Id, Name = x.Name, Code = x.Code, IsActive = x.IsActive })
            .ToListAsync(cancellationToken);

    public async Task<PaymentTypeEditDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        await _context.PaymentTypes.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new PaymentTypeEditDto
            {
                Id = x.Id, Name = x.Name, Code = x.Code, Description = x.Description, IsActive = x.IsActive
            }).FirstOrDefaultAsync(cancellationToken);

    public async Task<OperationResult> SaveAsync(PaymentTypeEditDto request, CancellationToken cancellationToken = default)
    {
        var entity = request.Id > 0
            ? await _context.PaymentTypes.FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken)
            : new PaymentType { CreatedOnUtc = DateTime.UtcNow };
        if (entity == null) return OperationResult.Failure("Payment type not found.");

        entity.Name = request.Name;
        entity.Code = request.Code.Trim().ToUpperInvariant();
        entity.Description = request.Description;
        entity.IsActive = request.IsActive;
        entity.ModifiedOnUtc = DateTime.UtcNow;

        if (request.Id == 0) await _context.PaymentTypes.AddAsync(entity, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return OperationResult.Success("Payment type saved.");
    }

    public async Task<OperationResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.PaymentTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity == null) return OperationResult.Failure("Payment type not found.");
        _context.PaymentTypes.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return OperationResult.Success("Payment type deleted.");
    }
}
