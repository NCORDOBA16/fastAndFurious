import { computed, effect, inject, Service, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { CatalogoApi } from '../../core/catalog/catalogo-api';
import { Ciudad } from '../../domain/models/ciudad.model';
import { CotizacionRequest, CotizacionResult } from '../../domain/models/cotizacion.model';
import { ParametrosNegocio } from '../../domain/models/parametros.model';
import { emptyParte, ParteEnvio, TipoDocumento } from '../../domain/models/parte.model';
import { VentaConfirmada } from '../../domain/models/venta.model';
import {
  isBlank,
  isValidAddress,
  isValidDeclaredValue,
  isValidDocument,
  isValidName,
  isValidPhone,
  isValidPositiveDecimal,
  mensajeDecimalPositivo,
  mensajeDireccion,
  mensajeDocumento,
  mensajeNombre,
  mensajeTelefono,
  mensajeTipoDocumento,
  mensajeValorDeclarado,
  volumeM3,
} from '../../domain/validators/field-validators';
import { CotizacionApi } from './cotizacion-api';

export interface AdmisionFormModel {
  remitente: ParteEnvio;
  destinatario: ParteEnvio;
  origenCiudadCodigo: string;
  destinoCiudadCodigo: string;
  largoM: number;
  anchoM: number;
  altoM: number;
  pesoKg: number;
  valorDeclarado: number;
}

export function emptyAdmisionForm(): AdmisionFormModel {
  return {
    remitente: emptyParte(),
    destinatario: emptyParte(),
    origenCiudadCodigo: '',
    destinoCiudadCodigo: '',
    largoM: 0,
    anchoM: 0,
    altoM: 0,
    pesoKg: 0,
    valorDeclarado: 0,
  };
}

function parteValida(parte: ParteEnvio): boolean {
  return (
    isValidDocument(parte.tipoDocumento, parte.numeroDocumento) &&
    isValidName(parte.primerNombre, true) &&
    isValidName(parte.segundoNombre, false) &&
    isValidName(parte.primerApellido, true) &&
    isValidName(parte.segundoApellido, false) &&
    isValidAddress(parte.direccion) &&
    isValidPhone(parte.telefono)
  );
}

export interface ErroresParte {
  tipoDocumento: string | null;
  numeroDocumento: string | null;
  primerNombre: string | null;
  segundoNombre: string | null;
  primerApellido: string | null;
  segundoApellido: string | null;
  direccion: string | null;
  telefono: string | null;
}

export interface ErroresAdmision {
  remitente: ErroresParte;
  destinatario: ErroresParte;
  origenCiudadCodigo: string | null;
  destinoCiudadCodigo: string | null;
  largoM: string | null;
  anchoM: string | null;
  altoM: string | null;
  pesoKg: string | null;
  valorDeclarado: string | null;
}

function erroresParte(parte: ParteEnvio): ErroresParte {
  return {
    tipoDocumento: mensajeTipoDocumento(parte.tipoDocumento),
    numeroDocumento: mensajeDocumento(parte.tipoDocumento, parte.numeroDocumento),
    primerNombre: mensajeNombre(parte.primerNombre, true, 'El primer nombre'),
    segundoNombre: mensajeNombre(parte.segundoNombre, false, 'El segundo nombre'),
    primerApellido: mensajeNombre(parte.primerApellido, true, 'El primer apellido'),
    segundoApellido: mensajeNombre(parte.segundoApellido, false, 'El segundo apellido'),
    direccion: mensajeDireccion(parte.direccion),
    telefono: mensajeTelefono(parte.telefono),
  };
}

function parteIniciada(parte: ParteEnvio): boolean {
  return (
    parte.tipoDocumento !== '' ||
    !isBlank(parte.numeroDocumento) ||
    !isBlank(parte.primerNombre) ||
    !isBlank(parte.segundoNombre) ||
    !isBlank(parte.primerApellido) ||
    !isBlank(parte.segundoApellido) ||
    !isBlank(parte.direccion) ||
    !isBlank(parte.telefono)
  );
}

function agregarMensaje(destino: string[], prefijo: string, mensaje: string | null): void {
  if (mensaje) {
    destino.push(`${prefijo}: ${mensaje}`);
  }
}

@Service()
export class AdmisionStore {
  private readonly catalogoApi = inject(CatalogoApi);
  private readonly cotizacionApi = inject(CotizacionApi);

  readonly form = signal<AdmisionFormModel>(emptyAdmisionForm());
  readonly ciudades = signal<Ciudad[]>([]);
  readonly parametros = signal<ParametrosNegocio | null>(null);
  readonly cotizacion = signal<CotizacionResult | null>(null);
  readonly cotizando = signal(false);
  readonly error = signal<string | null>(null);
  readonly venta = signal<VentaConfirmada | null>(null);
  readonly cargandoCatalogo = signal(false);

  readonly volumenM3 = computed(() => {
    const current = this.form();
    return volumeM3(current.largoM, current.anchoM, current.altoM);
  });

  readonly topeVolumenExcedido = computed(() => {
    const parametros = this.parametros();
    if (!parametros) {
      return false;
    }
    return this.volumenM3() > parametros.topeVolumenM3;
  });

  readonly topeValorExcedido = computed(() => {
    const parametros = this.parametros();
    if (!parametros) {
      return false;
    }
    return this.form().valorDeclarado > parametros.topeValorDeclarado;
  });

  readonly formularioValido = computed(() => {
    const current = this.form();
    return (
      parteValida(current.remitente) &&
      parteValida(current.destinatario) &&
      current.origenCiudadCodigo !== '' &&
      current.destinoCiudadCodigo !== '' &&
      isValidPositiveDecimal(current.largoM, 3) &&
      isValidPositiveDecimal(current.anchoM, 3) &&
      isValidPositiveDecimal(current.altoM, 3) &&
      isValidPositiveDecimal(current.pesoKg, null) &&
      isValidDeclaredValue(current.valorDeclarado)
    );
  });

  readonly formularioIniciado = computed(() => {
    const current = this.form();
    return (
      parteIniciada(current.remitente) ||
      parteIniciada(current.destinatario) ||
      current.origenCiudadCodigo !== '' ||
      current.destinoCiudadCodigo !== '' ||
      current.largoM > 0 ||
      current.anchoM > 0 ||
      current.altoM > 0 ||
      current.pesoKg > 0 ||
      current.valorDeclarado > 0
    );
  });

  readonly errores = computed<ErroresAdmision>(() => {
    const current = this.form();
    return {
      remitente: erroresParte(current.remitente),
      destinatario: erroresParte(current.destinatario),
      origenCiudadCodigo: current.origenCiudadCodigo ? null : 'Seleccione la ciudad de origen.',
      destinoCiudadCodigo: current.destinoCiudadCodigo ? null : 'Seleccione la ciudad de destino.',
      largoM: mensajeDecimalPositivo(current.largoM, 3, 'El largo'),
      anchoM: mensajeDecimalPositivo(current.anchoM, 3, 'El ancho'),
      altoM: mensajeDecimalPositivo(current.altoM, 3, 'El alto'),
      pesoKg: mensajeDecimalPositivo(current.pesoKg, null, 'El peso'),
      valorDeclarado: mensajeValorDeclarado(current.valorDeclarado),
    };
  });

  readonly mensajesValidacion = computed(() => {
    const errores = this.errores();
    const mensajes: string[] = [];
    agregarMensaje(mensajes, 'Remitente', errores.remitente.tipoDocumento);
    agregarMensaje(mensajes, 'Remitente', errores.remitente.numeroDocumento);
    agregarMensaje(mensajes, 'Remitente', errores.remitente.primerNombre);
    agregarMensaje(mensajes, 'Remitente', errores.remitente.segundoNombre);
    agregarMensaje(mensajes, 'Remitente', errores.remitente.primerApellido);
    agregarMensaje(mensajes, 'Remitente', errores.remitente.segundoApellido);
    agregarMensaje(mensajes, 'Remitente', errores.remitente.direccion);
    agregarMensaje(mensajes, 'Remitente', errores.remitente.telefono);
    agregarMensaje(mensajes, 'Destinatario', errores.destinatario.tipoDocumento);
    agregarMensaje(mensajes, 'Destinatario', errores.destinatario.numeroDocumento);
    agregarMensaje(mensajes, 'Destinatario', errores.destinatario.primerNombre);
    agregarMensaje(mensajes, 'Destinatario', errores.destinatario.segundoNombre);
    agregarMensaje(mensajes, 'Destinatario', errores.destinatario.primerApellido);
    agregarMensaje(mensajes, 'Destinatario', errores.destinatario.segundoApellido);
    agregarMensaje(mensajes, 'Destinatario', errores.destinatario.direccion);
    agregarMensaje(mensajes, 'Destinatario', errores.destinatario.telefono);
    agregarMensaje(mensajes, 'Origen', errores.origenCiudadCodigo);
    agregarMensaje(mensajes, 'Destino', errores.destinoCiudadCodigo);
    agregarMensaje(mensajes, 'Paquete', errores.largoM);
    agregarMensaje(mensajes, 'Paquete', errores.anchoM);
    agregarMensaje(mensajes, 'Paquete', errores.altoM);
    agregarMensaje(mensajes, 'Paquete', errores.pesoKg);
    agregarMensaje(mensajes, 'Paquete', errores.valorDeclarado);
    return mensajes;
  });

  readonly mostrarErrores = computed(() => this.formularioIniciado() && !this.formularioValido());

  readonly puedeConfirmar = computed(() => {
    return (
      this.formularioValido() &&
      !this.topeVolumenExcedido() &&
      !this.topeValorExcedido() &&
      this.cotizacion() !== null &&
      !this.cotizando() &&
      this.venta() === null
    );
  });

  readonly quoteRequest = computed<CotizacionRequest | null>(() => {
    if (!this.formularioValido() || this.topeVolumenExcedido() || this.topeValorExcedido()) {
      return null;
    }
    const current = this.form();
    return {
      origenCiudadCodigo: current.origenCiudadCodigo,
      destinoCiudadCodigo: current.destinoCiudadCodigo,
      remitente: current.remitente,
      destinatario: current.destinatario,
      largoM: current.largoM,
      anchoM: current.anchoM,
      altoM: current.altoM,
      pesoKg: current.pesoKg,
      valorDeclarado: current.valorDeclarado,
    };
  });

  constructor() {
    effect((onCleanup) => {
      const request = this.quoteRequest();
      this.cotizacion.set(null);
      if (!request) {
        this.cotizando.set(false);
        return;
      }
      this.cotizando.set(true);
      const timer = setTimeout(() => {
        void this.cotizar(request);
      }, 400);
      onCleanup(() => clearTimeout(timer));
    });
  }

  async loadCatalogos(): Promise<void> {
    this.cargandoCatalogo.set(true);
    this.error.set(null);
    try {
      const [ciudades, parametros] = await Promise.all([
        firstValueFrom(this.catalogoApi.getCiudades()),
        firstValueFrom(this.catalogoApi.getParametros()),
      ]);
      this.ciudades.set(ciudades);
      this.parametros.set(parametros);
    } catch (error) {
      this.error.set(error instanceof Error ? error.message : 'No fue posible cargar ciudades y parámetros.');
    } finally {
      this.cargandoCatalogo.set(false);
    }
  }

  patchForm(patch: Partial<AdmisionFormModel>): void {
    this.form.update((current) => ({ ...current, ...patch }));
    this.venta.set(null);
  }

  patchParte(lado: 'remitente' | 'destinatario', patch: Partial<ParteEnvio>): void {
    this.form.update((current) => ({
      ...current,
      [lado]: { ...current[lado], ...patch },
    }));
    this.venta.set(null);
  }

  setTipoDocumento(lado: 'remitente' | 'destinatario', tipoDocumento: TipoDocumento | ''): void {
    this.patchParte(lado, { tipoDocumento, numeroDocumento: '' });
  }

  async confirmar(): Promise<void> {
    const request = this.quoteRequest();
    if (!request || !this.puedeConfirmar()) {
      return;
    }
    this.error.set(null);
    try {
      const venta = await firstValueFrom(this.cotizacionApi.confirmarVenta(request));
      this.venta.set(venta);
    } catch (error) {
      this.error.set(error instanceof Error ? error.message : 'No fue posible confirmar la venta.');
    }
  }

  reset(): void {
    this.form.set(emptyAdmisionForm());
    this.cotizacion.set(null);
    this.venta.set(null);
    this.error.set(null);
  }

  private async cotizar(request: CotizacionRequest): Promise<void> {
    try {
      const result = await firstValueFrom(this.cotizacionApi.cotizar(request));
      this.cotizacion.set(result);
      this.error.set(null);
    } catch (error) {
      this.cotizacion.set(null);
      this.error.set(error instanceof Error ? error.message : 'No fue posible cotizar el envío.');
    } finally {
      this.cotizando.set(false);
    }
  }
}
