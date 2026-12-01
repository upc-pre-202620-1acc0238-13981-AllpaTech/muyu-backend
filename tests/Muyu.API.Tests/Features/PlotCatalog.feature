# language: es
Característica: Consulta del catálogo de parcelas
  Como comerciante
  Quiero consultar las parcelas que publican los agricultores
  Para decidir cuál financiar

  Escenario: El comerciante consulta una parcela publicada
    Dado que la agricultora "Ana Rojas" publicó la parcela "Esperanza" de "Papa" en "Cusco"
    Cuando el comerciante "Luis Vega" consulta el catálogo de parcelas
    Entonces el catálogo muestra la parcela "Esperanza" de "Papa" en "Cusco" con el estado "available"
    Y la parcela "Esperanza" pertenece a "Ana Rojas"

  Escenario: Una parcela financiada ya no puede financiarla otro comerciante
    Dado que la agricultora "Ana Rojas" publicó la parcela "Esperanza" de "Papa" en "Cusco"
    Y el comerciante "Luis Vega" financió la parcela "Esperanza"
    Cuando el comerciante "Eva Soto" consulta el catálogo de parcelas
    Entonces el catálogo muestra la parcela "Esperanza" de "Papa" en "Cusco" con el estado "funded"
    Y el comerciante "Eva Soto" no puede financiar la parcela "Esperanza"

  Escenario: El catálogo requiere una sesión iniciada
    Cuando un visitante sin sesión consulta el catálogo de parcelas
    Entonces la API rechaza la consulta por falta de autenticación
