import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, OnInit, signal } from '@angular/core';
import { FormControl, FormRecord, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize, Observable } from 'rxjs';

import { NOMBRES_ROL } from '../../core/auth/auth.models';
import { mensajeDeError } from '../../shared/errores';
import {
  AccionFila,
  Columna,
  Fila,
  Importacion,
  mostrarValor,
  NOMBRES_ACCION,
  NOMBRES_ESTADO,
  personaDe,
} from './planillas.models';
import { PlanillasService } from './planillas.service';

type Filtro = 'problemas' | 'avisos' | 'excluidas' | 'todas';

const FILTROS: readonly { filtro: Filtro; texto: string }[] = [
  { filtro: 'problemas', texto: 'Con problemas' },
  { filtro: 'avisos', texto: 'Con avisos' },
  { filtro: 'excluidas', texto: 'Excluidas' },
  { filtro: 'todas', texto: 'Todas' },
];

const FILAS_POR_PAGINA = 50;

/** Las filas de un archivo: qué se va a cargar, qué hay que corregir y la confirmación. */
@Component({
  selector: 'app-revisar-importacion',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './revisar-importacion.html',
})
export class RevisarImportacion implements OnInit {
  private readonly servicio = inject(PlanillasService);
  private readonly router = inject(Router);

  /** Viene de la ruta: /planillas/:id. */
  readonly id = input.required<string>();

  protected readonly importacion = signal<Importacion | null>(null);
  protected readonly errorDeCarga = signal<string | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly aviso = signal<string | null>(null);
  protected readonly guardando = signal(false);

  protected readonly filtro = signal<Filtro>('todas');
  protected readonly limite = signal(FILAS_POR_PAGINA);
  /** Id de la fila con el formulario abierto. */
  protected readonly abierta = signal<number | null>(null);
  protected readonly pregunta = signal<'confirmar' | 'cancelar' | null>(null);
  /** Se arma de nuevo al abrir cada fila, con las columnas de su hoja. */
  protected form = new FormRecord<FormControl<string>>({});

  protected readonly nombresSede = NOMBRES_ROL;
  protected readonly nombresEstado = NOMBRES_ESTADO;
  protected readonly nombresAccion = NOMBRES_ACCION;
  protected readonly personaDe = personaDe;
  protected readonly mostrarValor = mostrarValor;

  protected readonly pendiente = computed(() => this.importacion()?.resumen.estado === 'PENDIENTE');
  protected readonly filtros = computed(() =>
    FILTROS.map((f) => ({ ...f, cantidad: this.filtrar(f.filtro).length })).filter(
      (f) => f.cantidad > 0 || f.filtro === 'todas',
    ),
  );
  protected readonly filas = computed(() => this.filtrar(this.filtro()));
  protected readonly visibles = computed(() => this.filas().slice(0, this.limite()));
  /** Cuántas filas hay de cada tipo: pacientes nuevos, datos que se completan, etc. */
  protected readonly acciones = computed(() => {
    const filas = this.importacion()?.filas ?? [];
    return (Object.keys(NOMBRES_ACCION) as AccionFila[])
      .map((accion) => ({ accion, cantidad: filas.filter((f) => f.accion === accion).length }))
      .filter((a) => a.cantidad > 0);
  });

  ngOnInit(): void {
    this.servicio.obtener(this.id()).subscribe({
      next: (importacion) => {
        this.importacion.set(importacion);
        if (importacion.resumen.filasObservadas > 0) this.filtro.set('problemas');
      },
      error: (e: HttpErrorResponse) => this.errorDeCarga.set(mensajeDeError(e)),
    });
  }

  protected elegirFiltro(filtro: Filtro): void {
    this.filtro.set(filtro);
    this.limite.set(FILAS_POR_PAGINA);
    this.cerrar();
  }

  protected mostrarMas(): void {
    this.limite.update((n) => n + FILAS_POR_PAGINA);
  }

  protected columnas(fila: Fila): Columna[] {
    return this.importacion()?.hojas.find((h) => h.nombre === fila.hoja)?.columnas ?? [];
  }

  protected conError(fila: Fila, columna: Columna): boolean {
    return fila.mensajes.some((m) => m.error && m.columna === columna.clave);
  }

  protected alternar(fila: Fila): void {
    if (this.abierta() === fila.filaId) {
      this.cerrar();
      return;
    }
    this.pregunta.set(null);
    this.aviso.set(null);
    this.abrir(fila);
  }

  protected cerrar(): void {
    this.abierta.set(null);
    this.error.set(null);
  }

  protected guardar(fila: Fila): void {
    const cambios = Object.fromEntries(
      Object.entries(this.form.getRawValue())
        .map(([clave, valor]) => [clave, valor.trim()])
        .filter(([clave, valor]) => valor !== mostrarValor(fila.valores[clave]).trim()),
    );
    if (Object.keys(cambios).length === 0) {
      this.error.set('No cambiaste ningún dato.');
      return;
    }
    this.corregir(fila, cambios, false);
  }

  protected excluir(fila: Fila, excluida: boolean): void {
    this.corregir(fila, {}, excluida);
  }

  protected preguntar(pregunta: 'confirmar' | 'cancelar' | null): void {
    this.cerrar();
    this.aviso.set(null);
    this.pregunta.set(pregunta);
  }

  protected confirmar(id: number): void {
    this.enviar(this.servicio.confirmar(id), (importacion) => {
      this.importacion.set(importacion);
      this.pregunta.set(null);
      this.elegirFiltro('todas');
      const cargadas = importacion.resumen.filasAceptadas;
      this.aviso.set(cargadas === 1 ? 'Se cargó 1 fila.' : `Se cargaron ${cargadas} filas.`);
    });
  }

  protected cancelar(id: number): void {
    this.enviar(
      this.servicio.cancelar(id),
      () =>
        void this.router.navigate(['/planillas'], {
          state: { aviso: 'Se canceló la importación. No se cargó ningún paciente.' },
        }),
    );
  }

  private abrir(fila: Fila): void {
    this.form = new FormRecord(
      Object.fromEntries(
        this.columnas(fila).map((c) => [
          c.clave,
          new FormControl(mostrarValor(fila.valores[c.clave]), { nonNullable: true }),
        ]),
      ),
    );
    this.error.set(null);
    this.abierta.set(fila.filaId);
  }

  private corregir(fila: Fila, valores: Record<string, string>, excluida: boolean): void {
    const id = this.importacion()!.resumen.importacionId;
    this.enviar(this.servicio.corregir(id, fila.filaId, valores, excluida), (importacion) => {
      this.importacion.set(importacion);
      const actual = importacion.filas.find((f) => f.filaId === fila.filaId)!;
      if (actual.estado === 'OBSERVADA') {
        // Queda abierta, con lo que se guardó, para seguir corrigiendo.
        this.abrir(actual);
        this.error.set('La fila todavía tiene problemas.');
        return;
      }
      this.cerrar();
      this.aviso.set(
        `${fila.hoja}, fila ${fila.numero}: ` +
          (actual.estado === 'RECHAZADA' ? 'no se va a cargar.' : 'lista para cargar.'),
      );
      // Al resolver la última, se muestran todas en lugar de una lista vacía.
      if (this.filas().length === 0) this.filtro.set('todas');
    });
  }

  private enviar<T>(pedido: Observable<T>, alTerminar: (respuesta: T) => void): void {
    if (this.guardando()) return;
    this.guardando.set(true);
    this.error.set(null);
    this.aviso.set(null);
    pedido.pipe(finalize(() => this.guardando.set(false))).subscribe({
      next: alTerminar,
      error: (e: HttpErrorResponse) => this.error.set(mensajeDeError(e)),
    });
  }

  private filtrar(filtro: Filtro): Fila[] {
    const filas = this.importacion()?.filas ?? [];
    switch (filtro) {
      case 'problemas':
        return filas.filter((f) => f.estado === 'OBSERVADA');
      case 'avisos':
        return filas.filter((f) => f.estado === 'ACEPTADA' && f.mensajes.length > 0);
      case 'excluidas':
        return filas.filter((f) => f.estado === 'RECHAZADA');
      case 'todas':
        return filas;
    }
  }
}
