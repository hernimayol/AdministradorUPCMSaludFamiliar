import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { finalize, Observable } from 'rxjs';

import { NOMBRES_ROL, Sede } from '../../core/auth/auth.models';
import { AuthService } from '../../core/auth/auth.service';
import { mensajeDeError } from '../../shared/errores';
import { MAXIMO_MB, NOMBRES_ESTADO, ResumenImportacion } from './planillas.models';
import { PlanillasService } from './planillas.service';

/** Subir una planilla, descargar la vacía o exportar una sede, y las últimas importaciones. */
@Component({
  selector: 'app-planillas',
  imports: [DatePipe, RouterLink],
  templateUrl: './planillas.html',
})
export class Planillas {
  private readonly servicio = inject(PlanillasService);
  private readonly router = inject(Router);

  protected readonly sedes = inject(AuthService).sedes();
  protected readonly nombresSede = NOMBRES_ROL;
  protected readonly nombresEstado = NOMBRES_ESTADO;
  protected readonly maximoMb = MAXIMO_MB;
  /** Al cancelar una importación se vuelve acá con este dato. */
  protected readonly aviso: string | null =
    this.router.currentNavigation()?.extras.state?.['aviso'] ?? null;

  protected readonly importaciones = signal<ResumenImportacion[] | null>(null);
  protected readonly errorDeCarga = signal<string | null>(null);

  protected readonly archivo = signal<File | null>(null);
  /** Con una sola sede ya viene elegida y no se muestra. */
  protected readonly sede = signal<Sede | ''>(this.sedes.length === 1 ? this.sedes[0] : '');
  protected readonly subiendo = signal(false);
  protected readonly intentado = signal(false);
  protected readonly errorAlSubir = signal<string | null>(null);

  private readonly problemaArchivo = computed(() => {
    const archivo = this.archivo();
    if (!archivo) return 'Elegí un archivo.';
    if (!archivo.name.toLowerCase().endsWith('.xlsx'))
      return 'Tiene que ser un Excel (.xlsx). Si es de otro tipo, abrilo en Excel y guardalo como .xlsx.';
    if (archivo.size > MAXIMO_MB * 1024 * 1024) return `No puede pesar más de ${MAXIMO_MB} MB.`;
    return null;
  });
  /** No se muestra hasta que se elige un archivo o se intenta subir. */
  protected readonly errorArchivo = computed(() =>
    this.archivo() || this.intentado() ? this.problemaArchivo() : null,
  );

  protected readonly descargando = signal(false);
  protected readonly errorAlDescargar = signal<string | null>(null);

  constructor() {
    this.servicio
      .listar()
      .pipe(takeUntilDestroyed())
      .subscribe({
        next: (lista) => this.importaciones.set(lista),
        error: (e: HttpErrorResponse) => this.errorDeCarga.set(mensajeDeError(e)),
      });
  }

  protected elegirArchivo(campo: HTMLInputElement): void {
    this.archivo.set(campo.files?.[0] ?? null);
    this.errorAlSubir.set(null);
  }

  protected subir(evento: Event): void {
    evento.preventDefault();
    this.intentado.set(true);
    const archivo = this.archivo();
    const sede = this.sede();
    if (this.subiendo() || !archivo || this.problemaArchivo() || !sede) return;

    this.subiendo.set(true);
    this.errorAlSubir.set(null);
    this.servicio
      .subir(archivo, sede)
      .pipe(finalize(() => this.subiendo.set(false)))
      .subscribe({
        next: ({ resumen }) => void this.router.navigate(['/planillas', resumen.importacionId]),
        error: (e: HttpErrorResponse) => this.errorAlSubir.set(mensajeDeError(e)),
      });
  }

  protected descargarVacia(): void {
    this.descargar(this.servicio.descargarVacia());
  }

  protected exportar(sede: Sede): void {
    this.descargar(this.servicio.exportar(sede));
  }

  private descargar(pedido: Observable<Blob>): void {
    if (this.descargando()) return;
    this.descargando.set(true);
    this.errorAlDescargar.set(null);
    pedido.pipe(finalize(() => this.descargando.set(false))).subscribe({
      error: (e: HttpErrorResponse) => this.errorAlDescargar.set(mensajeDeError(e)),
    });
  }
}
