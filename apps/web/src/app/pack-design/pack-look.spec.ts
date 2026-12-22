import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import type { DesignColors, DesignSummary } from '../api-contracts';
import { AppearancePreferences } from '../appearance/appearance-preferences';
import { PackDesign } from './pack-design';
import { resolveLook } from './pack-look';

const light: DesignColors = {
  paper: '#ffffff',
  surface: '#f0f2f2',
  ink: '#151515',
  muted: '#565a5c',
  line: '#c9cccd',
  primary: '#151515',
  onPrimary: '#ffffff',
  accent: '#ffc21a',
  onAccent: '#151515',
};
const design: DesignSummary = {
  view: 'network',
  type: 'signage',
  corners: 'square',
  palette: { light },
  cover: { mark: 'DE', background: 'ink', foreground: 'paper' },
};
const site = { learner: true, site: 'full', dark: false } as const;

describe('pack look', () => {
  it('puts the learner first, then the site setting, then the pack', () => {
    expect(resolveLook(design, site)).toMatchObject({ view: 'network', colors: light });
    expect(resolveLook(design, { ...site, learner: false })).toBeNull();
    expect(resolveLook(design, { ...site, site: 'off' })).toBeNull();
    expect(resolveLook(design, { ...site, site: 'viewOnly' })).toEqual({
      view: 'network',
      dark: false,
    });
    expect(resolveLook(null, site)).toBeNull();
  });

  it('keeps Midnight colours when the pack has no dark palette', () => {
    const look = resolveLook(design, { ...site, dark: true });
    expect(look?.colors).toBeUndefined();
    expect(look?.type).toBe('signage');
    const dark = { ...light, paper: '#101010' };
    const both = { ...design, palette: { light, dark } };
    expect(resolveLook(both, { ...site, dark: true })?.colors).toBe(dark);
  });

  it('sets tokens on its own element and removes them when the learner opts out', () => {
    @Component({ imports: [PackDesign], template: '<div [lfPackDesign]="design()"></div>' })
    class Host {
      readonly design = signal(design);
    }
    const appearance = TestBed.inject(AppearancePreferences);
    appearance.initialize({ layout: 'sidebar', colorScheme: 'brand' });
    const fixture = TestBed.createComponent(Host);
    fixture.detectChanges();
    const element = fixture.nativeElement.querySelector('div') as HTMLElement;
    expect(element.style.getPropertyValue('--accent-fill')).toBe('#ffc21a');
    expect(element.dataset['packType']).toBe('signage');
    expect(document.documentElement.style.getPropertyValue('--accent-fill')).toBe('');
    appearance.setPackDesigns(false);
    fixture.detectChanges();
    expect(element.style.getPropertyValue('--accent-fill')).toBe('');
    expect(element.dataset['colorScheme']).toBeUndefined();
    appearance.reset();
  });
});
