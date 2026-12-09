// Funciones de navegador de SIGA: mapas Leaflet (visualización, dibujo de polígonos, selección de puntos),
// descargas de archivos e impresión. Se invocan desde Blazor por JS interop.
(function () {
    'use strict';

    const CENTRO_URUGUAY = [-32.6, -56.0];

    function escapar(texto) {
        const d = document.createElement('div');
        d.textContent = texto ?? '';
        return d.innerHTML;
    }

    function crearMapa(el) {
        if (el._siga) return el._siga;
        const mapa = L.map(el, { scrollWheelZoom: true, attributionControl: true }).setView(CENTRO_URUGUAY, 7);
        const calles = L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
            maxZoom: 19,
            attribution: '&copy; colaboradores de OpenStreetMap'
        });
        const satelite = L.tileLayer('https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{z}/{y}/{x}', {
            maxZoom: 19,
            attribution: 'Imágenes &copy; Esri'
        });
        calles.addTo(mapa);
        L.control.layers({ 'Mapa': calles, 'Satélite': satelite }, null, { position: 'topright' }).addTo(mapa);
        L.control.scale({ imperial: false }).addTo(mapa);
        const estado = { mapa, capas: L.featureGroup().addTo(mapa), edicion: null };
        el._siga = estado;
        // El contenedor puede haberse dimensionado después de crearse (pestañas, modales).
        setTimeout(() => mapa.invalidateSize(), 50);
        return estado;
    }

    function popup(c) {
        let html = c.etiqueta ? `<div class="fw-semibold">${escapar(c.etiqueta)}</div>` : '';
        if (c.detalle) html += `<div class="small">${escapar(c.detalle).replace(/\n/g, '<br>')}</div>`;
        if (c.url) html += `<a href="${encodeURI(c.url)}">Ver detalle</a>`;
        return html;
    }

    /**
     * Dibuja capas: [{ tipo: 'poligono'|'punto'|'celda', coordenadas: [[lat,lng],...], color, etiqueta, detalle, url, radio, peso }]
     */
    function dibujar(el, capas, ajustar) {
        const e = crearMapa(el);
        e.capas.clearLayers();
        for (const c of capas || []) {
            let capa;
            const color = c.color || '#2e7d32';
            if (c.tipo === 'poligono' && c.coordenadas?.length >= 3) {
                capa = L.polygon(c.coordenadas, { color, weight: 2, fillOpacity: c.peso ?? 0.2 });
            } else if (c.tipo === 'celda' && c.coordenadas?.length) {
                capa = L.circle(c.coordenadas[0], {
                    radius: c.radio || 250, color, weight: 1, fillColor: color, fillOpacity: 0.25 + 0.55 * (c.peso ?? 0.5)
                });
            } else if (c.coordenadas?.length) {
                capa = L.circleMarker(c.coordenadas[0], {
                    radius: c.radio || 7, color: '#fff', weight: 2, fillColor: color, fillOpacity: 0.95
                });
            }
            if (!capa) continue;
            const contenido = popup(c);
            if (contenido) capa.bindPopup(contenido);
            if (c.etiqueta) capa.bindTooltip(escapar(c.etiqueta), { sticky: true });
            e.capas.addLayer(capa);
        }
        if (ajustar !== false) encuadrar(e);
    }

    function encuadrar(e) {
        const limites = e.capas.getBounds();
        if (e.edicion?.capa) limites.extend(e.edicion.capa.getBounds());
        if (limites.isValid()) e.mapa.fitBounds(limites.pad(0.15), { maxZoom: 16 });
    }

    // ---------- Edición de polígono ----------

    function editarPoligono(el, dotnet, vertices) {
        const e = crearMapa(el);
        terminarEdicion(el);
        const ed = { modo: 'poligono', dotnet, vertices: (vertices || []).map(v => L.latLng(v[0], v[1])), marcadores: [] };
        ed.capa = L.polygon(ed.vertices, { color: '#e65100', weight: 3, fillOpacity: 0.15, dashArray: '6 4' }).addTo(e.mapa);
        ed.alClic = ev => { ed.vertices.push(ev.latlng); refrescar(e, true); };
        e.mapa.on('click', ed.alClic);
        e.edicion = ed;
        el.style.cursor = 'crosshair';
        refrescar(e, false);
        if (ed.vertices.length) encuadrar(e);
    }

    function refrescar(e, notificar) {
        const ed = e.edicion;
        if (!ed) return;
        ed.capa.setLatLngs(ed.vertices);
        ed.marcadores.forEach(m => m.remove());
        ed.marcadores = ed.vertices.map((v, i) => {
            const m = L.marker(v, {
                draggable: true,
                icon: L.divIcon({ className: 'siga-vertice', iconSize: [14, 14] }),
                title: 'Arrastre para mover · clic derecho para quitar'
            }).addTo(e.mapa);
            m.on('drag', ev => { ed.vertices[i] = ev.target.getLatLng(); ed.capa.setLatLngs(ed.vertices); });
            m.on('dragend', () => notificarPoligono(ed));
            m.on('contextmenu', () => { ed.vertices.splice(i, 1); refrescar(e, true); });
            return m;
        });
        if (notificar) notificarPoligono(ed);
    }

    function notificarPoligono(ed) {
        ed.dotnet.invokeMethodAsync('PoligonoCambiado', ed.vertices.map(v => [v.lat, v.lng]));
    }

    function deshacerVertice(el) {
        const e = el._siga;
        if (!e?.edicion || e.edicion.modo !== 'poligono' || !e.edicion.vertices.length) return;
        e.edicion.vertices.pop();
        refrescar(e, true);
    }

    function limpiarPoligono(el) {
        const e = el._siga;
        if (!e?.edicion || e.edicion.modo !== 'poligono') return;
        e.edicion.vertices = [];
        refrescar(e, true);
    }

    // ---------- Selección de punto ----------

    function elegirPunto(el, dotnet, lat, lng) {
        const e = crearMapa(el);
        terminarEdicion(el);
        const ed = { modo: 'punto', dotnet, marcador: null };
        const poner = (latlng, notificar) => {
            if (!ed.marcador) {
                ed.marcador = L.marker(latlng, { draggable: true }).addTo(e.mapa);
                ed.marcador.on('dragend', ev => {
                    const p = ev.target.getLatLng();
                    dotnet.invokeMethodAsync('PuntoElegido', p.lat, p.lng);
                });
            } else {
                ed.marcador.setLatLng(latlng);
            }
            if (notificar) dotnet.invokeMethodAsync('PuntoElegido', latlng.lat, latlng.lng);
        };
        ed.poner = poner;
        ed.alClic = ev => poner(ev.latlng, true);
        e.mapa.on('click', ed.alClic);
        e.edicion = ed;
        el.style.cursor = 'crosshair';
        if (lat != null && lng != null) {
            poner(L.latLng(lat, lng), false);
            e.mapa.setView([lat, lng], Math.max(e.mapa.getZoom(), 13));
        }
    }

    function moverPunto(el, lat, lng) {
        const ed = el._siga?.edicion;
        if (ed?.modo === 'punto' && lat != null && lng != null) {
            ed.poner(L.latLng(lat, lng), false);
            el._siga.mapa.panTo([lat, lng]);
        }
    }

    function terminarEdicion(el) {
        const e = el._siga;
        if (!e?.edicion) return;
        const ed = e.edicion;
        e.mapa.off('click', ed.alClic);
        ed.capa?.remove();
        ed.marcadores?.forEach(m => m.remove());
        ed.marcador?.remove();
        e.edicion = null;
        el.style.cursor = '';
    }

    function destruir(el) {
        if (!el?._siga) return;
        el._siga.mapa.remove();
        delete el._siga;
    }

    function ubicacionActual() {
        return new Promise(resolve => {
            if (!navigator.geolocation) return resolve(null);
            navigator.geolocation.getCurrentPosition(
                p => resolve([p.coords.latitude, p.coords.longitude]),
                () => resolve(null),
                { enableHighAccuracy: true, timeout: 10000 });
        });
    }

    // ---------- Archivos ----------

    function descargar(url, nombre) {
        const a = document.createElement('a');
        a.href = url;
        a.download = nombre || '';
        document.body.appendChild(a);
        a.click();
        a.remove();
    }

    window.siga = {
        mapa: { dibujar, editarPoligono, deshacerVertice, limpiarPoligono, elegirPunto, moverPunto, terminarEdicion, destruir,
                invalidar: el => el?._siga?.mapa.invalidateSize() },
        ubicacionActual,
        descargar,
        imprimir: () => window.print()
    };
})();
