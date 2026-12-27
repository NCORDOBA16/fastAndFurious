import { Service } from '@angular/core';

@Service()
export class Impresion {
  print(): void {
    window.print();
  }
}
