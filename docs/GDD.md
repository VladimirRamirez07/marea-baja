# Marea Baja - Documento de diseño

Versión 0.1. Los nombres y los números son un punto de partida y se ajustan probando el juego.

## 1. Concepto

Juego de gestión y sigilo en primera persona, con tono de sátira. El jugador llega sin dinero a un barrio costero y levanta un negocio clandestino mientras esquiva a la policía y a la banda que controla el muelle.

**Referencia:** Schedule I, en sensación de control, ciclo de juego y mezcla de gestión con humor.

**Identidad propia:** escenario, personajes, productos, interfaz, historia y marca son originales.

### Pilares

1. **Manos a la obra.** Producir y vender se hace con acciones físicas cortas, no con menús.
2. **Un barrio que te conoce.** Los vecinos tienen rutina, gustos y memoria.
3. **Ganar más es arriesgar más.** Cada mejora atrae más atención.

## 2. Escenario: Puerto Calma

Pueblo costero ficticio, pequeño y denso. Mide unos 117 por 110 metros más el muelle.

| Zona | Carácter | Lugares clave |
|---|---|---|
| Calle Central | Zona inicial, humilde y tranquila | Cuarto alquilado, pulpería, cajero, lavandería |
| Plaza Central | Mucha gente y mucha vigilancia | Mercado de Don Chepe, comisaría, iglesia, taxis |
| El Mirador | Loma con gradas y vista al pueblo | Casas altas, balcón, patios traseros |
| El Astillero | Trabajo pesado y escondites | Bodega, contenedores, grúa |
| El Malecón | Turistas que pagan más | Soda, playa, paseo |
| El Muelle | Territorio de la banda rival | Pescadería, cuadernos |

**Moverse:** el bus une cuatro paradas por $2 y diez minutos. No pasa en toque de queda ni si la policía persigue al jugador. El teléfono tiene mapa con pedidos, vecinos, tiendas y carteles.

**Lluvia:** llega en bloques de tres horas, cerca de una cuarta parte del tiempo. La policía ve 35% menos lejos y los vecinos pagan 20% más. La primera tarde siempre llueve.

**Segunda tienda:** Don Chepe vende más barato que Doña Mirna y es el único con coco rallado.

### Ladrillal

Segundo pueblo, al otro lado del Río Viejo. Se llega por un puente de metal al final de la avenida de la plaza, o en bus. Es de ladrillo, más urbano y más vigilado.

| Zona | Carácter | Lugares clave |
|---|---|---|
| Centro | Edificios de hasta cuatro pisos y neón | Tienda 24 horas, billar, ferretería, empeño |
| Las Bodegas | Bodega de ladrillo y patio cercado | Laboratorio, contenedores, casa rodante |
| El Motel | Cuartos en dos pisos y piscina | Segundo lugar para dormir |
| Comisaría | Patrullas y parque | Base de la policía |
| Las Casitas | Casas de madera con patio | Cuarto de cultivo |

**Gente:** Memo, Dante, Sami, Lupe, Profe Arce, Ivo, Doña Cuca y Poncho. Pagan entre 19 y 24 de base, más que en Puerto Calma. Wílmer presenta a Memo cuando confía en Teo.

**Policía:** Oficial Brenes y Oficial Solís de día, Cabo Cruz en el toque de queda. Dos patrullas encienden las luces de noche y durante una persecución.

**Tienda 24 horas:** la atiende Yuli. Vende los tres aditivos y paquetes de 30 bolsas.

**Interiores:** solo se entra a los lugares con función (tienda, bodega, cuarto de cultivo, motel). Las demás casas muestran un cuarto simulado detrás de la ventana.

| Lugar | Precio | Para qué sirve |
| --- | --- | --- |
| Cuarto 5 del motel | $80 en efectivo | Dormir y guardar producto en Ladrillal |
| Cuarto de cultivo | $350 del banco | Seis macetas para producir hoja lunar |
| Bodega de ladrillo | $900 del banco | Mezcla 3 ingredientes y empaca 5 dosis a la vez, con dos baúles |

Dentro de un lugar propio la policía no puede ver al jugador. El mapa del celular los muestra, en gris mientras estén en venta.

**Cultivo:** las plantas son inventadas. Cada riego dura 5 horas. Una planta da 3 hojas, o 4 si nunca se quedó seca. La primera cosecha de cada una abre su receta y la semilla siguiente.

| Planta | Semilla | Crece en | Producto | Valor |
| --- | --- | --- | --- | --- |
| Hierba lunar | $6 | 8 h | Bruma | x2 |
| Flor burbuja | $9 | 9 h | Espuma | x2.4 |
| Cactus brasa | $13 | 11 h | Brasa | x2.8 |
| Calabaza globo | $18 | 13 h | Globo | x3.3 |

**Herramientas:** Vilma las vende en su puesto, frente a la ferretería de Ladrillal. Se usan con la herramienta en la mano.

| Herramienta | Precio | Qué hace |
| --- | --- | --- |
| Abono | $8 | Sube un nivel la calidad de la planta |
| Acelerador | $10 | Crece la mitad de golpe y baja un nivel la calidad |
| Regador automático | $60 | La maceta no se vuelve a secar. Se queda instalado |
| Kit de secador | $150 | Hasta 12 hojas suben un nivel de calidad en 6 horas |
| Ampliación de baúl | $90 | Cualquier baúl pasa de 16 a 32 espacios |

La calidad de las hojas sube o baja un nivel lo que salga de la olla.

El teléfono muestra el mapa del pueblo donde está el jugador y permite ver el otro.

## 3. Personajes

- **Protagonista: Teo Salas.** Vuelve al barrio a cobrar una herencia que resulta ser una deuda.
- **Doña Mirna.** Dueña de la pulpería y del cuarto. Sabe todo lo que pasa.
- **Chispa.** Primer contacto y guía del tutorial.
- **Sargento Obando.** Policía terco, torpe y difícil de sobornar.
- **Los Cangrejos.** Banda que controla el muelle.

**Estilo:** low-poly caricaturesco. Cabezas grandes y angulosas, manos grandes, ropa de playa con colores planos y siluetas reconocibles de lejos.

## 4. Productos ficticios

Ninguno corresponde a una sustancia real. Las recetas son fantasía.

| Producto | Base | Efecto cómico en el cliente |
|---|---|---|
| Brisa | Alga luminosa | Camina despacio y relajado |
| Coral | Cristal de arrecife | Cambia de color según el humor |
| Trueno | Sal de tormenta | Camina en cámara rápida |
| Bruma | Hoja lunar | Brilla en la oscuridad |
| Espuma | Pétalo burbuja | Habla con voz aguda y suelta burbujas |
| Brasa | Espina de brasa | La piel se pone roja y echa humo por las orejas |
| Globo | Pulpa de globo | Se le infla la cabeza |

Los **aditivos** (sirope, menta, coco) suman un rasgo al producto. Cada cliente prefiere ciertos rasgos y paga más por ellos.

## 5. Ciclo de juego

1. Comprar insumos.
2. Producir con un minijuego corto.
3. Empacar.
4. Recibir pedidos por teléfono o buscar clientes.
5. Entregar sin ser visto y cobrar.
6. Invertir en equipo, locales y gente.

Un día dura unos 20 minutos reales. El toque de queda empieza a las 21:00 y afecta a todos, no solo al jugador.

### Economía del prototipo (Fase 2)

| Dato | Valor |
|---|---|
| Dinero inicial | $20 |
| Alga luminosa | $5 |
| Bolsas x10 | $3 |
| Menta o sirope | $2 |
| Olla grande | $120, pasa de 2 a 3 dosis por mezcla |
| Precio base por bolsita | $12 a $17 según el cliente |
| Calidad | Floja x0.7, buena x1, excelente x1.35 |
| Aditivo favorito | x1.4 |
| Espera entre compras | 75 segundos por cliente |

Si el jugador se queda sin dinero ni mercancía, Doña Mirna le fía un alga.

## 6. Controles

| Acción | Tecla |
|---|---|
| Moverse | W A S D |
| Correr | Shift |
| Saltar | Espacio |
| Agacharse | Ctrl |
| Interactuar | E |
| Usar objeto | Clic izquierdo |
| Soltar objeto | G |
| Pausa | Esc |
| Teléfono | Tab |
| Mapa | M |
| Linterna | F |
| Inventario rápido | 1 a 8 |

**Valores iniciales:** caminar 4 m/s, correr 6.5 m/s, agachado 2 m/s, salto de 1 m. Más adelante, bicicleta y moto.

## 7. Clientes

- Rutina diaria por horas: casa, trabajo, ocio.
- Gustos: un producto y dos rasgos favoritos.
- Confianza de 0 a 100. Sube con buenas entregas y baja con retrasos o mala calidad.
- Con confianza alta presentan a otros vecinos.
- Los turistas pagan más y, desde la Fase 4, llaman la atención.
- Un desconocido se vuelve contacto con una muestra gratis de calidad, o si un amigo con confianza 40 o más lo presenta.
- Los pedidos llegan por teléfono entre las 8:00 y las 19:00 y vencen en 5 horas. Pagan 25% más. Cumplir suma 8 de confianza y fallar resta 8.
- La confianza sube el precio hasta un 20%.

## 8. Policía

| Estado | Comportamiento |
|---|---|
| Tranquilo | Patrulla su ruta |
| Sospecha | Observa y se acerca |
| Registro | Detiene y revisa el inventario |
| Persecución | Corre detrás del jugador |
| Búsqueda | Revisa la última posición conocida, cada vez más lejos |

**Qué levanta sospecha** mientras un policía mira: llevar producto en la mano, correr o agacharse cerca de él, o estar en la calle durante el toque de queda. Vender a la vista provoca persecución inmediata.

**Cómo ve:** hasta 15 metros, en un cono hacia adelante y sin paredes de por medio. Agacharse y la noche reducen esa distancia; la linterna encendida la aumenta.

**Registro:** cooperar, intentar un soborno (60% de éxito) o correr. Si hay producto, lo decomisan y cobran 20% del efectivo (mínimo $15, nunca más de la mitad).

**Arresto:** decomiso, 30% del efectivo (mínimo $25, nunca más de la mitad) y tres horas perdidas. Lo guardado en el baúl está a salvo.

**Escapar:** romper la línea de visión y meterse en un contenedor, bajo la lancha o en el cuarto. Si ve al jugador esconderse, lo saca. Desde que nadie lo ve corre un contador de un minuto en pantalla. Si un policía lo vuelve a ver, el contador empieza de nuevo. Al llegar a cero, todos vuelven a su ronda.

**Toque de queda (21:00 a 5:00):** todos los vecinos están en casa y se suma la Cadete Rojas. Tocar puertas paga 50% más.

## 9. Progresión

### Dinero
- **Efectivo:** compra insumos, paga sueldos y se pierde en registros.
- **Banco:** paga los negocios y los locales grandes. El cajero acepta cualquier cifra y la policía no toca ese dinero.
- **Baúl:** también guarda efectivo. Al mover producto, el jugador elige cuántas unidades guarda o se lleva.

| Fachada | Precio | Ingreso por día |
|---|---|---|
| Lavandería Espuma | $300 | $35 |
| Soda El Ancla | $650 | $80 |
| Pescadería del Muelle | $1200 | $150 |

La pescadería solo se abre si Los Cangrejos pierden el muelle.

### Empleados
Trabajan con lo que hay en el baúl, también mientras el jugador duerme. Cobran a las 7:00; quien no cobra, descansa.

| Persona | Función | Contratar | Sueldo |
|---|---|---|---|
| Toño | Vende una bolsita cada 45 minutos, de 8:00 a 21:00 | $60 | $20 |
| Pulga | Hace 2 bolsitas por hora con un ingrediente y 2 bolsas | $90 | $30 |
| Mosca | Avisa si hay policía cerca y baja 30% la sospecha | $50 | $15 |

### Productos
| Producto | Ingrediente | Valor | Efecto | Se abre |
|---|---|---|---|---|
| Brisa | Alga luminosa, $5 | x1 | Relajado | Desde el inicio |
| Coral | Cristal de arrecife, $11 | x1.6 | Cambia de color | Al recuperar el malecón |
| Trueno | Sal de tormenta, $18 | x2.3 | Va en cámara rápida | Al terminar la historia |
| Bruma | Hoja lunar, se cultiva | x2 | Brilla en verde | Con la primera cosecha |

Espuma queda fuera de la primera versión.

### Historia
1. **La deuda.** Chispa explica que la herencia era una deuda de $150. Si se pasa el plazo, sube $30.
2. **El malecón.** Arrancar cinco carteles y vender cerca del mar hasta bajar la influencia de la banda a 30%.
3. **Crecer.** Comprar una fachada y contratar a alguien.
4. **Los cuadernos.** Robar tres cuadernos del muelle de noche, entre guardias.
5. **La decisión.** Entregarlos a Obando (la banda se va, se abre la pescadería y el sargento se hace el ciego) o venderlos a la banda por $800 y una tregua.

## 10. Presentación

| Mejora | Fase |
|---|---|
| Conversaciones con opciones y confianza | 3 |
| Historia principal y diálogos de misión | 5 |
| Modelos propios, texturas, iluminación, agua, vegetación y animaciones | 7 |
| Cinemáticas: llegada, advertencia de la banda, cuadernos y dos finales | 7 |

### Aspecto (Fase 7, parte 1)

- Referencia: calle nocturna con neón, neblina y charcos. Identidad propia: pueblo costero con colores gastados por el sol.
- Shaders propios: superficies con suciedad y humedad, charcos que reflejan la escena, ventanas con interior simulado, luz con volumen, neón, follaje con viento, mar y nubes.
- Texturas y modelos CC0. Los créditos están en [CREDITS.md](CREDITS.md).

### Detalle de los barrios (Fase 7)

Cada barrio de Puerto Calma tiene algo propio que se reconoce de lejos.

| Barrio | Qué lo hace suyo |
|---|---|
| El Mirador | Flores que caen sobre el muro de piedra, mural de la bahía, telescopio y guirnaldas de luces |
| El Astillero | Grúa de celosía, lanchas en reparación, contenedores corrugados y el ancla de la entrada |
| El Malecón | Sombrillas, tumbonas, red de voleibol, muro pintado con peces y lanchas varadas |
| El Muelle | Lanchas que se mecen, trampas de langosta, cañas y redes |
| La Plaza | Kiosco con baranda, rosa de los vientos en el suelo, banderines, mercado lleno y palomas |

- Las calles laterales tienen postes de luz, contraventanas, maceteros y el mural de la tortuga. Los patios, huertas y parrillas.
- Las palomas y gaviotas salen volando cuando el jugador se acerca y vuelven después.
- Los murales son arte propio, pintado por `Tools/make_murals.py`.
- Los colores lisos viven en los vértices y comparten un solo material, para que tanto detalle no cueste cuadros por segundo.

### Sonido (Fase 7)

Todo el sonido y la música se generan con `Tools/make_sounds.py`. No hay grabaciones ni archivos de otros.

- **Ambiente:** mar, río, viento, aves de día, grillos de noche, lluvia y truenos. Bajo techo todo se oye apagado y la lluvia golpea el techo.
- **Pasos:** cambian según el suelo: calle, madera, arena, césped y calle mojada.
- **Voces:** cada persona habla con sílabas sin palabras y un tono propio, siempre el mismo.
- **Música:** solo en el menú principal. Durante la partida se oye el pueblo.
- **Radios:** empiezan apagadas y se pueden encender.

### Cinemáticas (Fase 7)

Cinco escenas cortas dirigidas por código (`Scripts/Gameplay/Cinema`), porque la escena de Unity se genera y una línea de tiempo hecha a mano se perdería. Se saltan con Esc.

| Escena | Cuándo | Qué cuenta |
|---|---|---|
| La llegada | Partida nueva | Teo baja del bus y recibe el mensaje de Chispa |
| La advertencia | Al pagar la deuda | Tenaza amenaza a Teo y aparece la Patrona |
| Los cuadernos | Al robar el tercero | La deuda del tío ya estaba pagada |
| Final con la policía | Al entregar los cuadernos | Obando detiene a Tenaza y la Patrona se va en bus |
| Final con la Patrona | Al aceptar el trato | Teo se vuelve su socio |

Durante una escena el reloj se detiene, la policía no ve al jugador y los vecinos que estorban no se dibujan.

### Menú y partida guardada (Fase 7)

- **Menú principal:** el pueblo al anochecer pasa despacio detrás del menú. Continuar, nueva partida, opciones, controles y salir.
- **Opciones:** volumen, música del menú, velocidad del mouse, calidad gráfica y pantalla completa.
- **Guardado:** hay una partida y se guarda sola cada 45 segundos, después de mover dinero, al dormir, al volver al menú y al cerrar el juego. Nunca en medio de una conversación o una persecución, salvo al cerrar. El archivo anterior queda de respaldo.
- **Qué se guarda:** hora, lugar, dinero, banco, inventario, baúles, objetos en el suelo, plantas, propiedades, negocios, empleados, confianza y pedidos de los vecinos, e historia.

### Después de fumar

Todos los clientes sueltan humo, quedan con los ojos rojos y caminan más lento un rato. Los productos especiales suman su propio efecto.

### Vida en la calle (Fase 7)

- **Calles con reglas:** la gente prefiere la acera y cruza por los pasos peatonales. Si alguien corre, toma el camino más corto.
- **Sitio propio:** en cada lugar hay varios puntos para estar de pie y cada vecino ocupa uno distinto. Cada rato cambia de punto, y no todos salen a la misma hora.
- **Charlas:** dos vecinos que se encuentran se detienen, se miran y conversan. Lo que dicen aparece en un globo si el jugador está cerca.
- **El jugador:** los conocidos saludan y reclaman su pedido. También avisan si lleva producto en la mano. Un desconocido desconfía de quien anda agachado, y quien recibe un empujón se queja.
- **Persecuciones:** los desconocidos huyen. Los amigos se quedan y animan a correr.
- **Lluvia:** quien está de pie busca un techo cercano y cierra el paraguas. Quien camina apura el paso.
- **Vendedor:** camina hasta el cliente, entrega y vuelve a su esquina. Mientras el jugador duerme, la venta solo se anota.
- **Policía:** en cada esquina se detiene y mira a los lados.
- **Miradas:** la cabeza de cada persona sigue a quien tiene cerca.

## 11. Alcance

**Prototipo (Fases 1 y 2):** una calle, un cuarto, un producto, cinco clientes y una mejora comprable.

**Prueba de diversión:** si el ciclo no entretiene 15 minutos con arte provisional, se rediseña antes de seguir.

**Fuera de la primera versión:** multijugador, consolas y móviles.

## 12. Técnica

- Unity 6 con URP, C# e Input System.
- Datos en ScriptableObjects: productos, clientes y locales.
- Lógica de economía separada de las escenas, con pruebas automáticas.
- **Equipo objetivo:** gráfica integrada Intel Iris Xe, 1080p a 60 FPS, con pocas sombras en tiempo real y un máximo inicial de 25 personajes activos.
