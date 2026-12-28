import { iniciales } from './avatar';

describe('Avatar', () => {
  it.each([
    ['Ana María Pérez', 'AP'],
    ['  luis  ', 'LU'],
    ['Corrientes', 'CO'],
    ['', '?'],
  ])('las iniciales de "%s" son %s', (nombre, esperadas) => {
    expect(iniciales(nombre)).toBe(esperadas);
  });
});
