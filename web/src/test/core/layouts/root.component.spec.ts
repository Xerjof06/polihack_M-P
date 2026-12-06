import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { beforeEach, describe, expect, it } from 'vitest';
import { CnRootComponent } from '@Core/layouts/root/root.component';

describe('CnRootComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CnRootComponent],
      providers: [provideRouter([])],
    }).compileComponents();
  });

  it('AC-CN-02-1: renders only the homie brand logo with zero AI-slop or status widgets', () => {
    const fixture = TestBed.createComponent(CnRootComponent);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const header = el.querySelector('.cnShell__header');
    expect(header).not.toBeNull();

    const brand = header?.querySelector('.cnShell__brand');
    expect(brand).not.toBeNull();
    const logo = brand?.querySelector<HTMLImageElement>('img.cnShell__brand-logo');
    expect(logo).not.toBeNull();
    expect(logo?.getAttribute('src')).toBe('/images/homie-logo.png');
    expect(logo?.getAttribute('alt')).toBe('homie');
    expect(brand?.querySelector('svg.cnShell__brand-icon')).toBeNull();
    expect(brand?.querySelector('.cnShell__brand-name')).toBeNull();

    expect(header?.querySelector('.cnShell__meta')).toBeNull();
    expect(header?.querySelector('.cnShell__city-pill')).toBeNull();
    expect(header?.querySelector('.cnShell__brand-mark')).toBeNull();
    expect(header?.querySelector('cn-status')).toBeNull();

    const headerText = header?.textContent ?? '';
    expect(headerText).not.toContain('✦');
    expect(headerText).not.toContain('BETA');
    expect(headerText).not.toContain('PostgreSQL');

    const navLinks = Array.from(header?.querySelectorAll('.cnShell__nav-link') ?? []).map(node =>
      node.textContent?.trim(),
    );
    expect(navLinks).toEqual(['Clienți', 'Agenție']);
  });
});
