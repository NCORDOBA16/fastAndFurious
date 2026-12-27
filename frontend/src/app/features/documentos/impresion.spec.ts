import { TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { Impresion } from './impresion';

describe('Impresion', () => {
  it('delegates to window.print', () => {
    TestBed.configureTestingModule({});
    const print = vi.spyOn(window, 'print').mockImplementation(() => undefined);
    TestBed.inject(Impresion).print();
    expect(print).toHaveBeenCalled();
  });
});
