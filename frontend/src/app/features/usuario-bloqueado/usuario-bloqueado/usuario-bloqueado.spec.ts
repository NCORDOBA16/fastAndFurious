import { ComponentFixture, TestBed } from '@angular/core/testing';
import { UsuarioBloqueado } from './usuario-bloqueado';

describe('UsuarioBloqueado', () => {
  let fixture: ComponentFixture<UsuarioBloqueado>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [UsuarioBloqueado],
    }).compileComponents();
    fixture = TestBed.createComponent(UsuarioBloqueado);
    await fixture.whenStable();
  });

  it('shows the blocked message without internal navigation', () => {
    const root = fixture.nativeElement as HTMLElement;
    expect(root.textContent).toContain('Usuario bloqueado');
    expect(root.querySelector('a')).toBeNull();
    expect(root.querySelector('nav')).toBeNull();
  });
});
