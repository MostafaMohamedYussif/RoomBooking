import { DestroyRef, Directive, ElementRef, afterNextRender, inject, input } from '@angular/core';

/**
 * Fades and slides an element in the first time it scrolls into view.
 * Usage: <div [appReveal]="120"> (the value is an optional delay in ms, for staggering).
 */
@Directive({
  selector: '[appReveal]',
  host: { class: 'reveal' },
})
export class Reveal {
  readonly delay = input(0, { alias: 'appReveal', transform: (value: number | string) => Number(value) || 0 });

  constructor() {
    const element = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    const destroyRef = inject(DestroyRef);

    afterNextRender(() => {
      const observer = new IntersectionObserver(
        (entries) => {
          for (const entry of entries) {
            if (!entry.isIntersecting) continue;
            element.style.transitionDelay = `${this.delay()}ms`;
            element.classList.add('revealed');
            observer.disconnect();
          }
        },
        { threshold: 0.12 },
      );
      observer.observe(element);
      destroyRef.onDestroy(() => observer.disconnect());
    });
  }
}
