using FastAndFurious.Application.Contracts;
using FluentValidation;

namespace FastAndFurious.Application.Validation;

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.UserName).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(128);
    }
}

public sealed class ParteDtoValidator : AbstractValidator<ParteDto>
{
    private static readonly HashSet<string> DocumentTypes = ["CC", "CE", "NIT", "Pasaporte"];
    private static readonly System.Text.RegularExpressions.Regex NameRegex = new(@"^[\p{L}]+$", System.Text.RegularExpressions.RegexOptions.Compiled);
    private static readonly System.Text.RegularExpressions.Regex AddressRegex = new(@"^[\p{L}0-9 #\-.,]+$", System.Text.RegularExpressions.RegexOptions.Compiled);

    public ParteDtoValidator()
    {
        RuleFor(x => x.TipoDocumento)
            .NotEmpty()
            .Must(t => DocumentTypes.Contains(t))
            .WithMessage("El tipo de documento debe ser CC, CE, NIT o Pasaporte.");

        RuleFor(x => x.NumeroDocumento).NotEmpty();
        RuleFor(x => x).Custom((parte, context) =>
        {
            if (!IsDocumentValid(parte.TipoDocumento, parte.NumeroDocumento))
            {
                context.AddFailure(nameof(parte.NumeroDocumento), "El número de documento no cumple el formato del tipo indicado.");
            }
        });

        RuleFor(x => x.PrimerNombre).NotEmpty().Must(IsName).WithMessage("El primer nombre solo admite letras, tildes y ñ.");
        RuleFor(x => x.PrimerApellido).NotEmpty().Must(IsName).WithMessage("El primer apellido solo admite letras, tildes y ñ.");
        RuleFor(x => x.SegundoNombre)
            .Must(v => string.IsNullOrWhiteSpace(v) || IsName(v))
            .WithMessage("El segundo nombre solo admite letras, tildes y ñ.");
        RuleFor(x => x.SegundoApellido)
            .Must(v => string.IsNullOrWhiteSpace(v) || IsName(v))
            .WithMessage("El segundo apellido solo admite letras, tildes y ñ.");
        RuleFor(x => x.Direccion)
            .NotEmpty()
            .Must(v => AddressRegex.IsMatch(v))
            .WithMessage("La dirección solo admite letras, números, espacio, #, -, . y ,.");
        RuleFor(x => x.Telefono)
            .NotEmpty()
            .Matches(@"^\d{10}$")
            .WithMessage("El teléfono debe tener exactamente 10 dígitos.");
    }

    private static bool IsName(string? value) =>
        !string.IsNullOrWhiteSpace(value) && NameRegex.IsMatch(value);

    private static bool IsDocumentValid(string type, string number)
    {
        if (string.IsNullOrWhiteSpace(number))
        {
            return false;
        }

        return type switch
        {
            "CC" => System.Text.RegularExpressions.Regex.IsMatch(number, @"^\d{6,10}$"),
            "CE" => System.Text.RegularExpressions.Regex.IsMatch(number, @"^[A-Za-z0-9]{6,12}$"),
            "NIT" => System.Text.RegularExpressions.Regex.IsMatch(number, @"^\d{9,10}(-\d)?$"),
            "Pasaporte" => System.Text.RegularExpressions.Regex.IsMatch(number, @"^[A-Za-z0-9]{6,12}$"),
            _ => false
        };
    }
}

public sealed class PaqueteDtoValidator : AbstractValidator<PaqueteDto>
{
    public PaqueteDtoValidator()
    {
        RuleFor(x => x.LargoM).GreaterThan(0).Must(HasAtMostThreeDecimals).WithMessage("El largo admite hasta 3 decimales.");
        RuleFor(x => x.AnchoM).GreaterThan(0).Must(HasAtMostThreeDecimals).WithMessage("El ancho admite hasta 3 decimales.");
        RuleFor(x => x.AltoM).GreaterThan(0).Must(HasAtMostThreeDecimals).WithMessage("El alto admite hasta 3 decimales.");
        RuleFor(x => x.PesoKg).GreaterThan(0);
        RuleFor(x => x.ValorDeclarado)
            .GreaterThan(0)
            .Must(v => v == decimal.Truncate(v))
            .WithMessage("El valor declarado debe ser un entero COP.");
    }

    private static bool HasAtMostThreeDecimals(decimal value) =>
        decimal.Round(value, 3) == value;
}

public sealed class CotizacionRequestValidator : AbstractValidator<CotizacionRequest>
{
    public CotizacionRequestValidator()
    {
        RuleFor(x => x.OrigenCiudadCodigo).NotEmpty();
        RuleFor(x => x.DestinoCiudadCodigo).NotEmpty();
        RuleFor(x => x.Remitente).NotNull().SetValidator(new ParteDtoValidator());
        RuleFor(x => x.Destinatario).NotNull().SetValidator(new ParteDtoValidator());
        RuleFor(x => x.Paquete).NotNull().SetValidator(new PaqueteDtoValidator());
    }
}

public sealed class RegistrarVentaRequestValidator : AbstractValidator<RegistrarVentaRequest>
{
    public RegistrarVentaRequestValidator()
    {
        RuleFor(x => x.OrigenCiudadCodigo).NotEmpty();
        RuleFor(x => x.DestinoCiudadCodigo).NotEmpty();
        RuleFor(x => x.Remitente).NotNull().SetValidator(new ParteDtoValidator());
        RuleFor(x => x.Destinatario).NotNull().SetValidator(new ParteDtoValidator());
        RuleFor(x => x.Paquete).NotNull().SetValidator(new PaqueteDtoValidator());
    }
}

public sealed class ListarVentasRequestValidator : AbstractValidator<ListarVentasRequest>
{
    public ListarVentasRequestValidator()
    {
        RuleFor(x => x.Page).GreaterThan(0);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}
