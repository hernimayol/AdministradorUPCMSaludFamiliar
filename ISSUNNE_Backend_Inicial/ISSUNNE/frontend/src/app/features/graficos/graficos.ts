import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, OnInit, signal } from '@angular/core';
import { finalize } from 'rxjs';
import { RouterLink } from '@angular/router';

import { NOMBRES_ROL, Sede } from '../../core/auth/auth.models';
import { AuthService } from '../../core/auth/auth.service';
import { descargarArchivo } from '../../shared/descargas';
import { mensajeDeError } from '../../shared/errores';
import { hoy } from '../../shared/fechas';
import { mostrarNumero, mostrarPesos } from '../../shared/numeros';
import { Dato, Grafico, Serie } from './grafico';
import { CodigoPrograma, NOMBRES_PROGRAMA } from '../pacientes/pacientes.models';
import { Indicadores, mesesEntre, mesHace, nombreDeMes } from './graficos.models';

type Periodo = 'todo' | 'anio' | '12' | '6' | '3' | 'mes';

/** El reporte en PDF abarca hasta 36 meses, igual que en la API. */
export const MESES_DEL_REPORTE = 36;

// Cada color representa siempre lo mismo. Los pares se distinguen también con daltonismo.
const COLORES_SEDE: Record<Sede, string> = { CORRIENTES: '#257de0', CHACO: '#f47230' };
const ATENCIONES: Serie = { nombre: 'Atenciones', color: '#00b894' };
const CANCELADOS: Serie = { nombre: 'Turnos cancelados', color: '#6a4ce2' };

const METAS: Serie[] = [
  { nombre: 'Cumplen', color: '#008a17' },
  { nombre: 'No cumplen', color: '#f2a600' },
  { nombre: 'Sin medición', color: '#c2c2c2' },
];
// Los mismos colores que las metas: bien, mal y sin dato.
const DERIVACIONES: Serie[] = [
  { nombre: 'Asistieron', color: METAS[0].color },
  { nombre: 'Faltaron', color: METAS[1].color },
  { nombre: 'Sin dato', color: METAS[2].color },
];

/**
 * Los gráficos de un programa: atenciones y turnos cancelados, gastos, ingresos, bajas y derivaciones; en UPCM, también metas. La API envía todo sumado por mes, y acá se filtra. */
@Component({
  selector: 'app-graficos',
  imports: [Grafico, RouterLink],
  templateUrl: './graficos.html',
})
export class Graficos implements OnInit {
  private readonly http = inject(HttpClient);

  /** Viene de la ruta: cada programa es un submódulo. */
  readonly programa = input.required<CodigoPrograma>();
  protected readonly nombrePrograma = computed(() => NOMBRES_PROGRAMA[this.programa()]);

  protected readonly sedes = inject(AuthService).sedes();
  protected readonly nombresSede = NOMBRES_ROL;
  protected readonly mostrarPesos = mostrarPesos;
  protected readonly mostrarNumero = mostrarNumero;
  protected readonly periodos: { valor: Periodo; texto: string }[] = [
    { valor: 'todo', texto: 'Todo' },
    { valor: '3', texto: 'Últimos 3 meses' },
    { valor: '6', texto: 'Últimos 6 meses' },
    { valor: '12', texto: 'Últimos 12 meses' },
    { valor: 'anio', texto: 'Este año' },
    { valor: 'mes', texto: 'Último mes' },
  ];

  private readonly indicadores = signal<Indicadores | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly periodo = signal<Periodo>('todo');
  protected readonly sede = signal<Sede | ''>('');
  /** El mes elegido con el período "Un mes" (aaaa-mm). Empieza en el actual. */
  protected readonly mes = signal(hoy().slice(0, 7));

  /** Para elegir un mes: desde el primero con datos hasta el actual, el más reciente primero. */
  protected readonly meses = computed(() => {
    const i = this.indicadores();
    const propios = this.propios();
    const conDatos = propios
      ? [
          propios.gastos,
          propios.atenciones,
          propios.cancelaciones,
          propios.movimientos,
          propios.derivaciones,
        ]
          .flat()
          .map((x) => x.mes)
          .filter((m) => m !== null)
      : [];
    return mesesEntre([...conDatos, hoy().slice(0, 7), this.mes()])
      .reverse()
      .map((valor) => ({ valor, texto: `${nombreDeMes(valor, 'long')} de ${valor.slice(0, 4)}` }));
  });

  /** Lo de este programa. Las metas son solo de UPCM. */
  private readonly propios = computed(() => {
    const i = this.indicadores();
    if (!i) return null;
    const programa = this.programa();
    const esUpcm = programa === 'UPCM';
    return {
      gastos: i.gastos.filter((g) => g.programa === programa),
      atenciones: i.atenciones.filter((a) => a.programa === programa),
      cancelaciones: i.cancelaciones.filter((c) => c.programa === programa),
      metas: esUpcm ? i.metas : [],
      movimientos: i.movimientos.filter((m) => m.programa === programa),
      derivaciones: i.derivaciones.filter((d) => d.programa === programa),
    };
  });

  /** Lo que entra en los filtros. Al elegir un período, lo que no tiene fecha queda afuera. */
  protected readonly datos = computed(() => {
    const i = this.propios();
    if (!i) return null;
    const desde = this.desde();
    const hasta = this.periodo() === 'mes' ? desde : null;
    const entra = (x: { sede: Sede; mes: string | null }) =>
      (!this.sede() || x.sede === this.sede()) &&
      (desde === null || (x.mes !== null && x.mes >= desde)) &&
      (hasta === null || (x.mes !== null && x.mes <= hasta));
    return {
      gastos: i.gastos.filter(entra),
      atenciones: i.atenciones.filter(entra),
      cancelaciones: i.cancelaciones.filter(entra),
      movimientos: i.movimientos.filter(entra),
      derivaciones: i.derivaciones.filter(entra),
    };
  });

  /**
   * Los meses del reporte en PDF, los mismos del período elegido. Con "Todo", del primer mes con datos al actual (o al
   * último con datos, si hay turnos más adelante), hasta 36 meses: si hay más, los últimos.
   */
  protected readonly reporte = computed(() => {
    const actual = hoy().slice(0, 7);
    const periodo = this.periodo();
    let desde = this.desde() ?? actual;
    let hasta = periodo === 'mes' ? desde : actual;
    let recortado = false;
    if (periodo === 'todo') {
      const propios = this.propios();
      const meses = propios
        ? [propios.gastos, propios.atenciones, propios.movimientos, propios.derivaciones]
            .flat()
            .filter((x) => !this.sede() || x.sede === this.sede())
            .map((x) => x.mes)
            .filter((m) => m !== null)
            .sort()
        : [];
      desde = meses[0] && meses[0] < actual ? meses[0] : actual;
      hasta = meses.at(-1) && meses.at(-1)! > actual ? meses.at(-1)! : actual;
      const primero = mesHace(hasta, MESES_DEL_REPORTE - 1);
      if (desde < primero) {
        desde = primero;
        recortado = true;
      }
    }
    const texto = (m: string) => `${nombreDeMes(m, 'long').toLowerCase()} de ${m.slice(0, 4)}`;
    const sede = this.sede();
    return {
      desde,
      hasta,
      recortado,
      texto: desde === hasta ? texto(desde) : `${texto(desde)} a ${texto(hasta)}`,
      /** ", de Chaco" o ", una sección por sede". */
      sedes: sede
        ? `, de ${NOMBRES_ROL[sede]}`
        : this.sedes.length > 1
          ? ', una sección por sede'
          : '',
    };
  });
  protected readonly mesesDelReporte = MESES_DEL_REPORTE;
  protected readonly descargando = signal(false);
  protected readonly errorDelPdf = signal<string | null>(null);

  protected readonly seriesDeSede = computed<Serie[]>(() =>
    this.sedesVisibles().map((s) => ({ nombre: NOMBRES_ROL[s], color: COLORES_SEDE[s] })),
  );
  protected readonly seriesDeTurnos = [ATENCIONES, CANCELADOS];
  protected readonly seriesDeMotivos = [CANCELADOS];
  protected readonly seriesDeMetas = METAS;
  protected readonly seriesDeDerivaciones = DERIVACIONES;

  protected readonly gastos = computed(() => {
    const gastos = this.datos()?.gastos ?? [];
    const importePorSede = (filas: typeof gastos) =>
      this.sedesVisibles().map((s) => sumar(filas, (g) => (g.sede === s ? g.importe : 0)));
    const porNombre = (filas: typeof gastos) =>
      [...new Set(filas.map((g) => g.estudio))]
        .map((estudio) => ({
          etiqueta: estudio,
          valores: importePorSede(filas.filter((g) => g.estudio === estudio)),
        }))
        .filter((d) => sumar(d.valores, (v) => v) > 0)
        .sort((a, b) => sumar(b.valores, (v) => v) - sumar(a.valores, (v) => v));
    const estudios = gastos.filter((g) => g.clase === 'ESTUDIO');
    const atenciones = gastos.filter((g) => g.clase === 'ATENCION');
    const cantidadEstudios = sumar(estudios, (g) => g.cantidad);
    const cantidadAtenciones = sumar(atenciones, (g) => g.cantidad);
    return {
      total: sumar(gastos, (g) => g.importe),
      cantidad: cantidadEstudios + cantidadAtenciones,
      /** "7 estudios y 2 atenciones". */
      detalle: [
        cantidadEstudios &&
          `${mostrarNumero(cantidadEstudios)} ${cantidadEstudios === 1 ? 'estudio' : 'estudios'}`,
        cantidadAtenciones &&
          `${mostrarNumero(cantidadAtenciones)} ${cantidadAtenciones === 1 ? 'atención' : 'atenciones'}`,
      ]
        .filter(Boolean)
        .join(' y '),
      totalEstudios: sumar(estudios, (g) => g.importe),
      totalAtenciones: sumar(atenciones, (g) => g.importe),
      estudiosSinImporte: sumar(estudios, (g) => g.sinImporte),
      atencionesSinImporte: sumar(atenciones, (g) => g.sinImporte),
      delRegistro: sumar(gastos, (g) => (g.mesDelRegistro ? g.importe : 0)),
      sinMes: sumar(gastos, (g) => (g.mes === null ? g.importe : 0)),
      porMes: porMes(
        gastos.filter((g) => g.importe > 0),
        importePorSede,
      ),
      porEstudio: porNombre(estudios),
      porAtencion: porNombre(atenciones),
    };
  });

  protected readonly turnos = computed(() => {
    const { atenciones = [], cancelaciones = [] } = this.datos() ?? {};
    const atendidas = sumar(atenciones, (a) => a.atendidas);
    const canceladas = sumar(atenciones, (a) => a.canceladas);
    const motivos = [...new Set(cancelaciones.map((c) => c.tipo))]
      .map((tipo) => {
        const delTipo = cancelaciones.filter((c) => c.tipo === tipo);
        return {
          etiqueta: tipo,
          valores: [sumar(delTipo, (c) => c.cantidad)],
          textos: [...new Set(delTipo.flatMap((c) => c.textos))],
        };
      })
      .sort((a, b) => b.valores[0] - a.valores[0]);
    return {
      atendidas,
      canceladas,
      porcentaje: Math.round((canceladas / (atendidas + canceladas || 1)) * 100),
      sinMes: sumar(atenciones, (a) => (a.mes === null ? a.atendidas + a.canceladas : 0)),
      porMes: porMes(atenciones, (filas) => [
        sumar(filas, (a) => a.atendidas),
        sumar(filas, (a) => a.canceladas),
      ]),
      motivos,
    };
  });

  protected readonly movimientos = computed(() => {
    const movimientos = this.datos()?.movimientos ?? [];
    const porSede = (dato: 'ingresos' | 'bajas') => (filas: typeof movimientos) =>
      this.sedesVisibles().map((s) => sumar(filas, (m) => (m.sede === s ? m[dato] : 0)));
    const conDato = (dato: 'ingresos' | 'bajas') => movimientos.filter((m) => m[dato] > 0);
    return {
      ingresos: sumar(movimientos, (m) => m.ingresos),
      bajas: sumar(movimientos, (m) => m.bajas),
      ingresosSinMes: sumar(movimientos, (m) => (m.mes === null ? m.ingresos : 0)),
      bajasSinMes: sumar(movimientos, (m) => (m.mes === null ? m.bajas : 0)),
      ingresosPorMes: porMes(conDato('ingresos'), porSede('ingresos')),
      bajasPorMes: porMes(conDato('bajas'), porSede('bajas')),
    };
  });

  protected readonly derivaciones = computed(() => {
    const derivaciones = this.datos()?.derivaciones ?? [];
    const valores = (filas: typeof derivaciones) => [
      sumar(filas, (d) => d.asistieron),
      sumar(filas, (d) => d.faltaron),
      sumar(filas, (d) => d.sinDato),
    ];
    const [asistieron, faltaron, sinDato] = valores(derivaciones);
    const porProfesion = [...new Set(derivaciones.map((d) => d.profesion))]
      .map((profesion) => ({
        etiqueta: profesion,
        valores: valores(derivaciones.filter((d) => d.profesion === profesion)),
      }))
      .sort((a, b) => sumar(b.valores, (v) => v) - sumar(a.valores, (v) => v));
    return {
      total: asistieron + faltaron + sinDato,
      asistieron,
      faltaron,
      /** De los que se sabe si fueron. */
      porcentaje: Math.round((asistieron / (asistieron + faltaron || 1)) * 100),
      sinMes: sumar(derivaciones, (d) => (d.mes === null ? sumar(valores([d]), (v) => v) : 0)),
      porMes: porMes(derivaciones, valores),
      porProfesion,
    };
  });

  /** Un gráfico por sede, porque cada una tiene sus metas. No depende del período. */
  protected readonly metas = computed(() =>
    this.sedesVisibles().map((sede) => ({
      sede,
      datos: (this.propios()?.metas ?? [])
        .filter((m) => m.sede === sede)
        .map((m): Dato => {
          const medidos = m.cumplen + m.noCumplen;
          return {
            etiqueta: `${m.nombre}\n${m.objetivo}`,
            nombre: `${m.nombre} (${m.objetivo})`,
            valores: [m.cumplen, m.noCumplen, m.sinMedicion],
            resumen: medidos
              ? `${m.cumplen} de ${medidos} (${Math.round((m.cumplen / medidos) * 100)} %)`
              : 'Sin medir',
          };
        }),
    })),
  );

  ngOnInit(): void {
    this.http.get<Indicadores>('/api/indicadores').subscribe({
      next: (indicadores) => this.indicadores.set(indicadores),
      error: (e: HttpErrorResponse) => this.error.set(mensajeDeError(e)),
    });
  }

  /** El PDF con los indicadores del programa, la sede y el período elegidos. */
  protected descargarPdf(): void {
    if (this.descargando()) return;
    const { desde, hasta } = this.reporte();
    const sede = this.sede();
    const params: Record<string, string> = { programa: this.programa(), desde, hasta };
    if (sede) params['sede'] = sede;
    const sedes = (sede ? [sede] : this.sedes).map((s) => NOMBRES_ROL[s]).join(' y ');
    this.descargando.set(true);
    this.errorDelPdf.set(null);
    descargarArchivo(
      this.http,
      '/api/reportes/indicadores',
      `ISSUNNE indicadores ${this.nombrePrograma()} ${sedes} ${desde} a ${hasta}.pdf`,
      params,
    )
      .pipe(finalize(() => this.descargando.set(false)))
      .subscribe({ error: (e: HttpErrorResponse) => this.errorDelPdf.set(mensajeDeError(e)) });
  }

  protected elegirPeriodo(evento: Event): void {
    this.periodo.set((evento.target as HTMLSelectElement).value as Periodo);
  }

  protected elegirMes(evento: Event): void {
    this.mes.set((evento.target as HTMLSelectElement).value);
  }

  protected elegirSede(evento: Event): void {
    this.sede.set((evento.target as HTMLSelectElement).value as Sede | '');
  }

  /** Primer mes del período (aaaa-mm), o null si no hay límite. Cuenta el mes actual. */
  private desde(): string | null {
    const actual = hoy().slice(0, 7);
    const periodo = this.periodo();
    if (periodo === 'todo') return null;
    if (periodo === 'mes') return this.mes();
    return periodo === 'anio' ? `${actual.slice(0, 4)}-01` : mesHace(actual, Number(periodo) - 1);
  }

  private sedesVisibles(): readonly Sede[] {
    const elegida = this.sede();
    return elegida ? [elegida] : this.sedes;
  }
}

function sumar<T>(filas: readonly T[], valor: (fila: T) => number): number {
  return filas.reduce((suma, fila) => suma + valor(fila), 0);
}

/** Un dato por mes, sin saltear los meses vacíos del medio. */
function porMes<T extends { mes: string | null }>(
  filas: T[],
  valores: (filas: T[]) => number[],
): Dato[] {
  const meses = filas.map((f) => f.mes).filter((m) => m !== null);
  return mesesEntre(meses).map((mes, i) => ({
    // El año va en el primer mes y en cada enero.
    etiqueta:
      nombreDeMes(mes, 'short') + (i === 0 || mes.endsWith('-01') ? `\n${mes.slice(0, 4)}` : ''),
    nombre: `${nombreDeMes(mes, 'long')} de ${mes.slice(0, 4)}`,
    valores: valores(filas.filter((f) => f.mes === mes)),
  }));
}
