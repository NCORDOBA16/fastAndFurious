import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { Component, inject, OnInit } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ParteEnvio, TIPOS_DOCUMENTO, TipoDocumento } from '../../../domain/models/parte.model';
import {
  filterAddressInput,
  filterDecimalInput,
  filterDocumentInput,
  filterIntegerInput,
  filterNameInput,
  filterPhoneInput,
} from '../../../domain/validators/field-validators';
import { AdmisionStore } from '../admision-store';

@Component({
  selector: 'app-admision',
  imports: [CurrencyPipe, DecimalPipe, RouterLink],
  templateUrl: './admision.html',
  styleUrl: './admision.scss',
})
export class Admision implements OnInit {
  protected readonly store = inject(AdmisionStore);
  protected readonly tipos = TIPOS_DOCUMENTO;

  ngOnInit(): void {
    void this.store.loadCatalogos();
  }

  onParte(lado: 'remitente' | 'destinatario', field: keyof ParteEnvio, raw: string): void {
    const tipo = this.store.form()[lado].tipoDocumento;
    let value = raw;
    if (field === 'numeroDocumento') {
      value = filterDocumentInput(tipo, raw);
    } else if (field === 'primerNombre' || field === 'segundoNombre' || field === 'primerApellido' || field === 'segundoApellido') {
      value = filterNameInput(raw);
    } else if (field === 'direccion') {
      value = filterAddressInput(raw);
    } else if (field === 'telefono') {
      value = filterPhoneInput(raw);
    }
    this.store.patchParte(lado, { [field]: value });
  }

  onTipo(lado: 'remitente' | 'destinatario', tipo: string): void {
    this.store.setTipoDocumento(lado, tipo as TipoDocumento | '');
  }

  onDimension(field: 'largoM' | 'anchoM' | 'altoM' | 'pesoKg', raw: string): void {
    const filtered = filterDecimalInput(raw, field === 'pesoKg' ? 3 : 3);
    this.store.patchForm({ [field]: filtered === '' ? 0 : Number(filtered) });
  }

  onValor(raw: string): void {
    const filtered = filterIntegerInput(raw);
    this.store.patchForm({ valorDeclarado: filtered === '' ? 0 : Number(filtered) });
  }

  ciudadNombre(codigo: string): string {
    return this.store.ciudades().find((ciudad) => ciudad.codigo === codigo)?.nombre ?? codigo;
  }
}
