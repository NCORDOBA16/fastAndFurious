using System.Text.Json;
using FastAndFurious.Application.Abstractions;
using FastAndFurious.Application.Contracts;
using FastAndFurious.Application.Validation;
using FastAndFurious.Domain.Entities;
using FastAndFurious.Domain.Exceptions;
using FastAndFurious.Domain.Settlement;
using FluentValidation;

namespace FastAndFurious.Application.UseCases.Sales;

public sealed class CotizarUseCase : IUseCase<CotizacionRequest, LiquidacionResponse>
{
    private readonly IParametrosRepository _parametros;
    private readonly ICiudadRepository _ciudades;
    private readonly SettlementService _settlement;
    private readonly IValidator<CotizacionRequest> _validator;

    public CotizarUseCase(
        IParametrosRepository parametros,
        ICiudadRepository ciudades,
        SettlementService settlement,
        IValidator<CotizacionRequest> validator)
    {
        _parametros = parametros;
        _ciudades = ciudades;
        _settlement = settlement;
        _validator = validator;
    }

    public async Task<LiquidacionResponse> ExecuteAsync(CotizacionRequest request, CancellationToken ct)
    {
        await _validator.EnsureValidAsync(request, ct);
        await EnsureCitiesExistAsync(_ciudades, request.OrigenCiudadCodigo, request.DestinoCiudadCodigo, ct);
        var tariffs = await _parametros.GetTariffParametersAsync(ct);
        var result = _settlement.Settle(ToSettlement(request.Paquete), tariffs);
        return ToResponse(result);
    }

    internal static SettlementRequest ToSettlement(PaqueteDto paquete) => new()
    {
        LengthM = paquete.LargoM,
        WidthM = paquete.AnchoM,
        HeightM = paquete.AltoM,
        WeightKg = paquete.PesoKg,
        DeclaredValue = paquete.ValorDeclarado
    };

    internal static LiquidacionResponse ToResponse(SettlementResult result) => new(
        result.VolumeM3,
        result.ValorBruto,
        result.PorcentajeDeclarado,
        result.CargoDeclarado,
        result.Subtotal,
        result.Iva,
        result.Total);

    internal static async Task EnsureCitiesExistAsync(
        ICiudadRepository ciudades,
        string origen,
        string destino,
        CancellationToken ct)
    {
        if (await ciudades.FindByCodigoAsync(origen, ct) is null)
        {
            throw new ContractValidationException("La ciudad de origen no existe en el catálogo.");
        }

        if (await ciudades.FindByCodigoAsync(destino, ct) is null)
        {
            throw new ContractValidationException("La ciudad de destino no existe en el catálogo.");
        }
    }
}

public sealed class RegistrarVentaUseCase : IUseCase<RegistrarVentaCommand, VentaResponse>
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private readonly IParametrosRepository _parametros;
    private readonly ICiudadRepository _ciudades;
    private readonly IVentaRepository _ventas;
    private readonly IRemesaSequence _sequence;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEventPublisher _events;
    private readonly SettlementService _settlement;
    private readonly IValidator<RegistrarVentaRequest> _validator;
    private readonly TimeProvider _timeProvider;

    public RegistrarVentaUseCase(
        IParametrosRepository parametros,
        ICiudadRepository ciudades,
        IVentaRepository ventas,
        IRemesaSequence sequence,
        IUnitOfWork unitOfWork,
        IEventPublisher events,
        SettlementService settlement,
        IValidator<RegistrarVentaRequest> validator,
        TimeProvider timeProvider)
    {
        _parametros = parametros;
        _ciudades = ciudades;
        _ventas = ventas;
        _sequence = sequence;
        _unitOfWork = unitOfWork;
        _events = events;
        _settlement = settlement;
        _validator = validator;
        _timeProvider = timeProvider;
    }

    public async Task<VentaResponse> ExecuteAsync(RegistrarVentaCommand command, CancellationToken ct)
    {
        await _validator.EnsureValidAsync(command.Request, ct);
        await CotizarUseCase.EnsureCitiesExistAsync(
            _ciudades,
            command.Request.OrigenCiudadCodigo,
            command.Request.DestinoCiudadCodigo,
            ct);

        var tariffs = await _parametros.GetTariffParametersAsync(ct);
        var settlement = _settlement.Settle(CotizarUseCase.ToSettlement(command.Request.Paquete), tariffs);

        Venta? persisted = null;
        await _unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var remesa = await _sequence.NextAsync(token);
            var utcNow = _timeProvider.GetUtcNow().UtcDateTime;
            var venta = new Venta
            {
                Id = Guid.NewGuid(),
                RemittanceNumber = remesa,
                UsuarioId = command.UsuarioId,
                OrigenCiudadCodigo = command.Request.OrigenCiudadCodigo,
                DestinoCiudadCodigo = command.Request.DestinoCiudadCodigo,
                RemitenteJson = JsonSerializer.Serialize(command.Request.Remitente, JsonOptions),
                DestinatarioJson = JsonSerializer.Serialize(command.Request.Destinatario, JsonOptions),
                LargoM = command.Request.Paquete.LargoM,
                AnchoM = command.Request.Paquete.AnchoM,
                AltoM = command.Request.Paquete.AltoM,
                VolumenM3 = settlement.VolumeM3,
                PesoKg = command.Request.Paquete.PesoKg,
                ValorDeclarado = command.Request.Paquete.ValorDeclarado,
                SoldAtUtc = utcNow,
                Liquidacion = new Liquidacion
                {
                    ValorBruto = settlement.ValorBruto,
                    PorcentajeDeclarado = settlement.PorcentajeDeclarado,
                    CargoDeclarado = settlement.CargoDeclarado,
                    Subtotal = settlement.Subtotal,
                    Iva = settlement.Iva,
                    Total = settlement.Total
                }
            };
            venta.Liquidacion.VentaId = venta.Id;
            await _ventas.AddAsync(venta, token);
            persisted = venta;
        }, ct);

        var saved = persisted ?? throw new InvalidOperationException("La venta no se persistió.");
        await _events.PublishVentaRegistradaAsync(new VentaRegistradaEvent
        {
            VentaId = saved.Id,
            RemittanceNumber = saved.RemittanceNumber,
            SoldAtUtc = saved.SoldAtUtc
        }, ct);

        return await MapVentaAsync(saved, ct);
    }

    private async Task<VentaResponse> MapVentaAsync(Venta venta, CancellationToken ct)
    {
        var loaded = await _ventas.GetByIdAsync(venta.Id, ct) ?? venta;
        return VentaMapper.ToResponse(loaded);
    }
}

public sealed class ListarVentasUseCase : IUseCase<ListarVentasRequest, PagedVentasResponse>
{
    private readonly IVentaRepository _ventas;
    private readonly IValidator<ListarVentasRequest> _validator;

    public ListarVentasUseCase(IVentaRepository ventas, IValidator<ListarVentasRequest> validator)
    {
        _ventas = ventas;
        _validator = validator;
    }

    public async Task<PagedVentasResponse> ExecuteAsync(ListarVentasRequest request, CancellationToken ct)
    {
        await _validator.EnsureValidAsync(request, ct);
        var (items, total) = await _ventas.ListAsync(request.Page, request.PageSize, request.Remesa, ct);
        var mapped = items.Select(VentaMapper.ToListItem).ToArray();
        return new PagedVentasResponse(mapped, request.Page, request.PageSize, total);
    }
}

public sealed class ObtenerVentaUseCase : IUseCase<Guid, VentaResponse>
{
    private readonly IVentaRepository _ventas;

    public ObtenerVentaUseCase(IVentaRepository ventas)
    {
        _ventas = ventas;
    }

    public async Task<VentaResponse> ExecuteAsync(Guid request, CancellationToken ct)
    {
        var venta = await _ventas.GetByIdAsync(request, ct)
            ?? throw new ResourceNotFoundException("La venta no existe.");
        return VentaMapper.ToResponse(venta);
    }
}

internal static class VentaMapper
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public static VentaResponse ToResponse(Venta venta)
    {
        var remitente = JsonSerializer.Deserialize<ParteDto>(venta.RemitenteJson, JsonOptions)
            ?? throw new InvalidOperationException("Remitente persistido inválido.");
        var destinatario = JsonSerializer.Deserialize<ParteDto>(venta.DestinatarioJson, JsonOptions)
            ?? throw new InvalidOperationException("Destinatario persistido inválido.");
        var liq = venta.Liquidacion ?? throw new InvalidOperationException("Liquidación persistida ausente.");

        return new VentaResponse(
            venta.Id,
            venta.RemittanceNumber,
            venta.OrigenCiudadCodigo,
            venta.OrigenCiudad?.Nombre ?? venta.OrigenCiudadCodigo,
            venta.DestinoCiudadCodigo,
            venta.DestinoCiudad?.Nombre ?? venta.DestinoCiudadCodigo,
            remitente,
            destinatario,
            venta.LargoM,
            venta.AnchoM,
            venta.AltoM,
            venta.VolumenM3,
            venta.PesoKg,
            venta.ValorDeclarado,
            new DateTimeOffset(DateTime.SpecifyKind(venta.SoldAtUtc, DateTimeKind.Utc)),
            new LiquidacionResponse(venta.VolumenM3, liq.ValorBruto, liq.PorcentajeDeclarado, liq.CargoDeclarado, liq.Subtotal, liq.Iva, liq.Total));
    }

    public static VentaListItemResponse ToListItem(Venta venta)
    {
        var remitente = JsonSerializer.Deserialize<ParteDto>(venta.RemitenteJson, JsonOptions);
        var destinatario = JsonSerializer.Deserialize<ParteDto>(venta.DestinatarioJson, JsonOptions);
        return new VentaListItemResponse(
            venta.Id,
            venta.RemittanceNumber,
            venta.OrigenCiudad?.Nombre ?? venta.OrigenCiudadCodigo,
            remitente?.Direccion ?? string.Empty,
            venta.DestinoCiudad?.Nombre ?? venta.DestinoCiudadCodigo,
            destinatario?.Direccion ?? string.Empty,
            venta.PesoKg,
            venta.ValorDeclarado,
            new DateTimeOffset(DateTime.SpecifyKind(venta.SoldAtUtc, DateTimeKind.Utc)),
            venta.Liquidacion?.Total ?? 0);
    }
}
