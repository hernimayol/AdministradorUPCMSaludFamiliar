import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, output, signal } from '@angular/core';
import { finalize, Observable } from 'rxjs';

import { NOMBRES_ROL } from '../../core/auth/auth.models';
import { mensajeDeError } from '../../shared/errores';
import { FechaPipe } from '../../shared/fechas';
import { mostrarNumero, mostrarPesos } from '../../shared/numeros';
import { Baja } from './baja';
import { Derivaciones } from './derivaciones';
import { Familiares } from './familiares';
import { HbA1c } from './hba1c';
import {
  Atencion,
  ClaseGasto,
  ColumnaFicha,
  ColumnasFicha,
  Gasto,
  leerPesos,
  ProgramaFicha,
  Valores,
} from './ficha.models';
import { FichaService } from './ficha.service';
import { FormularioDatos } from './formulario-datos';
import { ListaDatos } from './lista-datos';

/** Qué atención se está cargando o modificando. Con id null, es una nueva. */
interface EdicionAtencion {
  tipo: 'atencion';
  id: string | null;
  cancelada: boolean;
}
type Edicion = { tipo: 'registro' } | EdicionAtencion | { tipo: 'gasto'; id: number | null };

/** Un turno cancelado no tiene estudios ni mediciones. */
const DATOS_DE_CANCELADO = ['fecha', 'cancelado', 'motivoAusencia', 'observaciones'];

/** Tienen las mismas claves en los datos de ingreso y en cada atención. "imc" y "pa" se calculan. */
const EVOLUCION = [
  { clave: 'peso', titulo: 'Peso kg' },
  { clave: 'imc', titulo: 'IMC' },
  { clave: 'cintura', titulo: 'Cintura cm' },
  { clave: 'pa', titulo: 'Presión' },
  { clave: 'hba1c', titulo: 'HbA1c %' },
  { clave: 'ldl', titulo: 'LDL' },
  { clave: 'tg', titulo: 'TG' },
];

const CLASES: { clase: ClaseGasto; titulo: string }[] = [
  { clase: 'ESTUDIO', titulo: 'Estudios' },
  { clase: 'ATENCION', titulo: 'Atenciones' },
];

/** Un programa de la ficha: datos de ingreso, atenciones, gastos y derivaciones; metas en UPCM y familiares en Salud Familiar. */
@Component({
  selector: 'app-ficha-programa',
  imports: [Baja, Derivaciones, Familiares, FechaPipe, FormularioDatos, HbA1c, ListaDatos],
  templateUrl: './ficha-programa.html',
})
export class FichaPrograma {
  private readonly servicio = inject(FichaService);
  private readonly fecha = new FechaPipe();

  readonly pacienteId = input.required<number>();
  readonly programa = input.required<ProgramaFicha>();
  readonly columnas = input.required<ColumnasFicha>();
  readonly cambio = output<ProgramaFicha>();

  /** El formulario abierto: de a uno por programa. */
  protected readonly edicion = signal<Edicion | null>(null);
  /** Id de la atención que muestra sus datos. */
  protected readonly abierta = signal<string | null>(null);
  /** Id de la atención o del gasto que se está por borrar. */
  protected readonly porBorrar = signal<string | number | null>(null);
  protected readonly guardando = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly errores = signal<Record<string, string>>({});
  protected readonly aviso = signal<string | null>(null);

  protected readonly nombresSede = NOMBRES_ROL;
  protected readonly mostrarPesos = mostrarPesos;
  protected readonly mostrarNumero = mostrarNumero;

  protected readonly esUpcm = computed(() => this.programa().codigo === 'UPCM');
  protected readonly columnasRegistro = computed(() =>
    this.esUpcm() ? this.columnas().registroUpcm : this.columnas().saludFamiliar,
  );
  /** Cada programa registra datos distintos en sus atenciones. */
  protected readonly columnasAtencion = computed(() =>
    this.esUpcm() ? this.columnas().atencionUpcm : this.columnas().atencionSaludFamiliar,
  );
  /** La fecha y si se canceló ya están en el encabezado de la atención. */
  protected readonly columnasDetalle = computed(() =>
    this.columnasAtencion().filter((c) => c.clave !== 'fecha' && c.clave !== 'cancelado'),
  );
  /** Atenciones que figuran en la planilla, pero no están en el sistema. */
  protected readonly sinCargar = computed(
    () => this.programa().vecesAtendido - this.programa().atencionesCargadas,
  );

  protected readonly evolucion = computed(() => {
    const { valores, imc, fechaIngreso, atenciones } = this.programa();
    const filas = [
      { titulo: 'Ingreso', fecha: fechaIngreso, datos: medidas(valores, imc) },
      ...atenciones.map((a) => ({
        titulo: this.titulo(a),
        fecha: a.fecha,
        datos: medidas(a.valores, a.imc),
      })),
    ].filter((f) => Object.keys(f.datos).length > 0);
    // Con una sola medición no hay nada que comparar.
    if (filas.length < 2) return null;
    return { filas, columnas: EVOLUCION.filter((c) => filas.some((f) => f.datos[c.clave])) };
  });

  /** Los gastos usan el mismo formulario que los demás datos. */
  protected readonly columnasGasto = computed<ColumnaFicha[]>(() => {
    const base: ColumnaFicha = {
      clave: '',
      titulo: '',
      grupo: 'GASTO',
      tipo: 'TEXTO',
      opciones: [],
      minimo: null,
      maximo: null,
      futura: false,
      codigo: null,
    };
    // Solo los que se usan. Uno que se dejó de usar sigue en el gasto que ya lo tiene.
    const activos = this.programa().tiposDeGasto.filter((t) => t.activo);
    const grupos = CLASES.map(({ clase, titulo }) => ({
      titulo,
      opciones: activos.filter((t) => t.clase === clase).map((t) => t.nombre),
    }));
    return [
      { ...base, clave: 'fecha', titulo: 'Fecha', tipo: 'FECHA' },
      {
        ...base,
        clave: 'categoria',
        titulo: 'Estudio o atención',
        opciones: grupos.flatMap((g) => g.opciones),
        gruposDeOpciones: grupos,
      },
      { ...base, clave: 'importe', titulo: 'Importe en pesos', tipo: 'IMPORTE', minimo: 0 },
      { ...base, clave: 'observaciones', titulo: 'Observaciones' },
    ];
  });

  /** Los gastos separados en estudios y atenciones, con el total de cada uno. Solo los que tienen alguno. */
  protected readonly gastosPorClase = computed(() => {
    const gastos = this.programa().gastos;
    return CLASES.map(({ clase, titulo }) => {
      const lista = gastos.filter((g) => g.clase === clase);
      return {
        clase,
        titulo,
        gastos: lista,
        total: lista.reduce((s, g) => s + (g.importe ?? 0), 0),
      };
    }).filter((g) => g.gastos.length > 0);
  });

  /**
   * En UPCM, la última atención si es la 2ª o una posterior y no tiene el próximo control: después de la 1ª el
   * paciente vuelve cuando tiene los estudios, pero desde la 2ª hay que darle el turno. Null si no falta.
   */
  protected readonly faltaProximo = computed(() => {
    const { codigo, baja, atenciones } = this.programa();
    if (codigo !== 'UPCM' || baja) return null;
    const ultima = atenciones.filter((a) => !a.cancelada).at(-1);
    return ultima && (ultima.orden ?? 0) >= 2 && !ultima.valores['proximo'] ? ultima : null;
  });

  protected titulo(a: Atencion): string {
    return a.cancelada ? 'Turno cancelado' : `${a.orden}ª atención`;
  }

  /** Lo principal de la visita, para verlo sin abrirla. */
  protected resumen(a: Atencion): string {
    if (a.cancelada) return String(a.valores['motivoAusencia'] ?? 'Sin motivo cargado');
    const { peso, pa } = medidas(a.valores, null);
    const motivo = a.valores['motivoConsulta'];
    const proximo = a.valores['proximo'];
    const turno =
      proximo &&
      `${this.esUpcm() ? 'Próximo control' : 'Próximo turno'} ${this.fecha.transform(String(proximo))}`;
    return [motivo, peso && `${peso} kg`, pa && `Presión ${pa}`, turno].filter(Boolean).join(' · ');
  }

  protected valoresDeGasto(g: Gasto): Valores {
    return {
      categoria: g.nombre,
      fecha: g.fecha?.slice(0, 10) ?? '',
      importe: g.importe ?? '',
      observaciones: g.observaciones ?? '',
    };
  }

  protected columnasDeAtencion(e: EdicionAtencion): ColumnaFicha[] {
    return this.columnasAtencion().filter(
      (c) =>
        // En una nueva ya se eligió con el botón. Al modificar, se puede corregir.
        (e.id !== null || c.clave !== 'cancelado') &&
        (!e.cancelada || DATOS_DE_CANCELADO.includes(c.clave)),
    );
  }

  protected editandoAtencion(id: string | null): EdicionAtencion | null {
    const e = this.edicion();
    return e?.tipo === 'atencion' && e.id === id ? e : null;
  }

  protected editandoGasto(id: number | null): boolean {
    const e = this.edicion();
    return e?.tipo === 'gasto' && e.id === id;
  }

  protected editar(edicion: Edicion | null): void {
    this.limpiar();
    this.edicion.set(edicion);
  }

  protected alternar(a: Atencion): void {
    this.editar(null);
    this.abierta.update((id) => (id === a.id ? null : a.id));
  }

  protected preguntarBorrar(id: string | number | null): void {
    this.editar(null);
    this.porBorrar.set(id);
  }

  protected guardarRegistro(valores: Record<string, string>): void {
    this.enviar(
      this.servicio.guardarRegistro(this.pacienteId(), this.programa().vinculoId, valores),
      'Se guardaron los datos.',
    );
  }

  protected guardarAtencion(e: EdicionAtencion, cambios: Record<string, string>): void {
    const { atenciones, vinculoId } = this.programa();
    const actual = atenciones.find((a) => a.id === e.id);
    const valores = { ...cambios };
    if (!actual && e.cancelada) valores['cancelado'] = 'Sí';
    // En la planilla, 0 en el número de control quiere decir turno cancelado: si vino, ese número ya no vale.
    if (actual?.cancelada && 'cancelado' in cambios && actual.valores['numero'] === 0)
      valores['numero'] = '';

    let aviso = 'Se guardaron los cambios.';
    if (!actual) aviso = e.cancelada ? 'Se cargó el turno cancelado.' : 'Se cargó la atención.';
    this.enviar(
      this.servicio.guardarAtencion(this.pacienteId(), vinculoId, e.id, valores),
      aviso,
      // Queda abierta la que se guardó. Si es nueva, es la que antes no estaba.
      (p) => {
        const nueva = p.atenciones.find((a) => !atenciones.some((otra) => otra.id === a.id));
        this.abierta.set(nueva?.id ?? e.id);
      },
    );
  }

  protected guardarGasto(gasto: Gasto | null, cambios: Record<string, string>): void {
    const importe =
      cambios['importe'] === undefined ? (gasto?.importe ?? null) : leerPesos(cambios['importe']);
    if (cambios['importe'] && importe === null) {
      this.error.set('Hay datos para corregir.');
      this.errores.set({ importe: 'Escribí solo el número, por ejemplo 12500 o 12.500,50.' });
      return;
    }
    const nombre = cambios['categoria'] ?? gasto?.nombre ?? '';
    const codigo = this.programa().tiposDeGasto.find((t) => t.nombre === nombre)?.codigo;
    if (!codigo) {
      this.error.set('Hay datos para corregir.');
      this.errores.set({ categoria: 'Elegí un estudio o una atención.' });
      return;
    }
    this.enviar(
      this.servicio.guardarGasto(
        this.pacienteId(),
        this.programa().vinculoId,
        gasto?.gastoId ?? null,
        {
          categoria: codigo,
          fecha: (cambios['fecha'] ?? gasto?.fecha) || null,
          importe,
          observaciones: (cambios['observaciones'] ?? gasto?.observaciones) || null,
        },
      ),
      'Se guardó el gasto.',
    );
  }

  protected borrarAtencion(a: Atencion): void {
    this.enviar(
      this.servicio.borrarAtencion(this.pacienteId(), this.programa().vinculoId, a.id),
      a.cancelada ? 'Se borró el turno cancelado.' : 'Se borró la atención.',
      () => this.abierta.set(null),
    );
  }

  protected borrarGasto(g: Gasto): void {
    this.enviar(
      this.servicio.borrarGasto(this.pacienteId(), this.programa().vinculoId, g.gastoId),
      'Se borró el gasto.',
    );
  }

  private enviar(
    pedido: Observable<ProgramaFicha>,
    aviso: string,
    alTerminar?: (programa: ProgramaFicha) => void,
  ): void {
    if (this.guardando()) return;
    this.guardando.set(true);
    this.error.set(null);
    this.errores.set({});
    pedido.pipe(finalize(() => this.guardando.set(false))).subscribe({
      next: (programa) => {
        this.editar(null);
        this.aviso.set(aviso);
        this.cambio.emit(programa);
        alTerminar?.(programa);
      },
      error: (e: HttpErrorResponse) => {
        this.errores.set(e.error?.errores ?? {});
        this.error.set(mensajeDeError(e));
      },
    });
  }

  private limpiar(): void {
    this.error.set(null);
    this.errores.set({});
    this.aviso.set(null);
    this.porBorrar.set(null);
  }
}

/** Las mediciones de la evolución, listas para mostrar. Solo están las que tienen dato. */
function medidas(valores: Valores, imc: number | null): Record<string, string> {
  const datos: Record<string, string> = {};
  for (const { clave } of EVOLUCION) {
    const valor = valores[clave];
    if (typeof valor === 'number') datos[clave] = mostrarNumero(valor);
  }
  if (imc !== null) datos['imc'] = mostrarNumero(imc);
  if (valores['pas'] !== undefined || valores['pad'] !== undefined)
    datos['pa'] = `${valores['pas'] ?? '—'}/${valores['pad'] ?? '—'}`;
  return datos;
}
