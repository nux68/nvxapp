import { ComponentFixture, TestBed, waitForAsync } from '@angular/core/testing';
import { NO_ERRORS_SCHEMA } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { provideIonicAngular } from '@ionic/angular';
import { TranslocoService } from '@jsverse/transloco';

import { SuperUserPageComponent } from './super-user-page.component';
import { PlansMode } from '../../../ClientServer-Service/Infrastructure/BaseConfiguration/Models/base-configuration-model';

// Configurazione di base del SuperUser: pagina con un solo form (modalita' piani e dati del promotore), Conferma e Annulla standard
describe('SuperUserPageComponent', () => {
  let component: SuperUserPageComponent;
  let fixture: ComponentFixture<SuperUserPageComponent>;

  beforeEach(waitForAsync(() => {
    TestBed.configureTestingModule({
      declarations: [ SuperUserPageComponent ],
      imports: [ReactiveFormsModule],
      providers: [
        provideIonicAngular(),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: TranslocoService, useValue: { translate: (k: string) => k } }
      ],
      schemas: [NO_ERRORS_SCHEMA]
    }).compileComponents();

    fixture = TestBed.createComponent(SuperUserPageComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }));

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('parte da "Tutti i piani"', () => {
    expect(component._editForm.get('plansMode')?.value).toBe(PlansMode.AllPlans);
  });

  it('i dati del promotore sono facoltativi ma le email devono essere valide', () => {
    expect(component._editForm.valid).toBeTrue();
    component._editForm.get('contactEmail')?.setValue('non-una-email');
    expect(component._editForm.valid).toBeFalse();
    component._editForm.get('contactEmail')?.setValue('info@esempio.it');
    expect(component._editForm.valid).toBeTrue();
  });
});
