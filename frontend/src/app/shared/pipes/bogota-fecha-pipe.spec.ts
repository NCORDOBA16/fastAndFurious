import { BogotaFechaPipe } from './bogota-fecha-pipe';

describe('BogotaFechaPipe', () => {
  const pipe = new BogotaFechaPipe();

  it('formats UTC timestamps in America/Bogota', () => {
    const formatted = pipe.transform('2026-12-26T15:00:00Z');
    expect(formatted).toContain('2026');
    expect(formatted.length).toBeGreaterThan(8);
  });

  it('returns empty string for invalid values', () => {
    expect(pipe.transform(null)).toBe('');
    expect(pipe.transform('no-es-fecha')).toBe('');
  });
});
