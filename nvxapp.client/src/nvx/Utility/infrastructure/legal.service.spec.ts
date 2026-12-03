import { TestBed } from '@angular/core/testing';
import { HttpBackend } from '@angular/common/http';
import { TranslocoService } from '@jsverse/transloco';
import { LegalService } from './legal.service';
import { BaseConfigurationService } from '../../ClientServer-Service/Infrastructure/BaseConfiguration/base-configuration.service';
import { LicenseService } from '../../ClientServer-Service/Infrastructure/License/license.service';
import { LegalAcceptanceService } from '../../ClientServer-Service/Infrastructure/Legal/legal-acceptance.service';
import { LanguageService } from './language.service';
import { LEGAL_DOCUMENTS, legalUpdated, legalUrl, legalVersion, LEGAL_UPDATED, LEGAL_VERSION } from './legal-documents';

// Pagine legali: segnaposto dei dati del promotore e dei limiti Free, collegamenti nei testi, elenco dei documenti
describe('LegalService', () => {
  let service: LegalService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        { provide: HttpBackend, useValue: { handle: () => { throw new Error('non usato'); } } },
        { provide: BaseConfigurationService, useValue: {} },
        { provide: LicenseService, useValue: {} },
        { provide: LegalAcceptanceService, useValue: { versionOf: () => null, loadVersions: () => {} } },
        { provide: LanguageService, useValue: { current: 'it', locale: 'it' } },
        { provide: TranslocoService, useValue: { translate: (k: string) => k } }
      ]
    });
    service = TestBed.inject(LegalService);
  });

  it('un dato non ancora letto diventa "in corso di definizione", mai un dato inventato', () => {
    expect(service.fill('Scrivi a {email}')).toBe('Scrivi a legal.common.undefined');
    expect(service.fill('Limite: {domandeAI}')).toBe('Limite: legal.common.undefined');
  });

  it('un segnaposto sconosciuto resta com\'e\'', () => {
    expect(service.fill('{nonEsiste}')).toBe('{nonEsiste}');
  });

  it('i collegamenti [testo](/url) diventano pezzi con url', () => {
    const pezzi = service.segments('Vedi [Informativa privacy](/legal/privacy) e basta.');
    expect(pezzi.length).toBe(3);
    expect(pezzi[0].url).toBeUndefined();
    expect(pezzi[1]).toEqual({ text: 'Informativa privacy', url: '/legal/privacy' });
    expect(pezzi[2].text).toBe(' e basta.');
  });

  it('le parentesi quadre senza url restano testo (modelli da compilare)', () => {
    const pezzi = service.segments('Titolare: [ragione sociale]');
    expect(pezzi.length).toBe(1);
    expect(pezzi[0].text).toBe('Titolare: [ragione sociale]');
  });
});

describe('legal-documents', () => {
  it('ogni documento ha un id univoco e un url /legal/<id>', () => {
    const ids = LEGAL_DOCUMENTS.map(d => d.id);
    expect(new Set(ids).size).toBe(ids.length);
    expect(legalUrl('privacy')).toBe('/legal/privacy');
    expect(legalUrl()).toBe('/legal');
  });

  it('versione e data predefinite valgono per tutti i documenti senza valori propri', () => {
    const doc = LEGAL_DOCUMENTS[0];
    expect(legalVersion({ ...doc, version: undefined })).toBe(LEGAL_VERSION);
    expect(legalUpdated({ ...doc, updated: undefined })).toBe(LEGAL_UPDATED);
    expect(legalVersion({ ...doc, version: '2.1' })).toBe('2.1');
  });
});
