import { PageToolbarComponent } from './page-toolbar.component';

// il pannello del menu impostazioni si chiude prima di aprire la pagina "Chat e voce" (componente senza DOM: solo la logica)
describe('PageToolbarComponent: Configura chat e voce', () => {
  function crea(dismiss: () => Promise<boolean>) {
    const eventi: string[] = [];
    const c: any = Object.create(PageToolbarComponent.prototype);
    c.menuImpostazioniAperto = true;
    c.menuImpostazioni = { dismiss: () => { eventi.push('dismiss'); return dismiss(); } };
    c.navCtrl = { navigateForward: (url: string) => { eventi.push('naviga:' + url); } };
    return { c: c as PageToolbarComponent, eventi };
  }

  it('chiude il pannello e solo dopo apre la pagina', async () => {
    let chiuso!: () => void;
    const { c, eventi } = crea(() => new Promise<boolean>(r => { chiuso = () => r(true); }));
    const fatto = c.apriChatPreference();
    expect(c.menuImpostazioniAperto).toBeFalse();
    expect(eventi).toEqual(['dismiss']);            // la pagina non e ancora aperta: il pannello si sta chiudendo
    chiuso();
    await fatto;
    expect(eventi).toEqual(['dismiss', 'naviga:/chatpreference']);
  });

  it('se la chiusura fallisce la pagina si apre comunque', async () => {
    const { c, eventi } = crea(() => Promise.reject(new Error('gia chiuso')));
    await c.apriChatPreference();
    expect(eventi).toEqual(['dismiss', 'naviga:/chatpreference']);
  });
});
