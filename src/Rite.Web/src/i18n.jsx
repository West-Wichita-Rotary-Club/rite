import { createContext, useContext, useMemo, useState } from "react";

// Trimmed from docs/js/i18n.js's `copy` dictionary to the seven in-scope
// content surfaces (history, stories, alumni, resources, FAQ, schools,
// impact) plus shared chrome, plus the account/login/register/claim/memory
// copy ported from docs/js/i18n.js's `account`/`claim`/`memor*` keys — that
// mocked UI now lives here directly instead of only on the legacy preview.
const copy = {
  en: {
    siteSub: "Intercountry Teacher Exchange",
    motto: "Service Above Self",
    heroTitle: "Teach. Learn. Connect.",
    heroBody:
      "RITE brings teachers, schools, Rotary clubs, and host families together across Kansas, Panama, and Argentina to exchange practical teaching strategies and build lasting relationships.",
    heroPrimary: "See how it works",
    heroSecondary: "Read the stories",
    areasAlt: "RITE: Teach. Learn. Connect. — connecting educators in Wichita, Panama, and Argentina",
    nav: {
      about: "About RITE",
      participate: "Participate",
      community: "Community",
      home: "Home",
      history: "History",
      stories: "Stories",
      directory: "Alumni",
      schools: "Schools & Clubs",
      resources: "Resources",
      faq: "FAQ",
      impact: "Impact"
    },
    audience: {
      cardsTitle: "Find your path in RITE",
      cardsIntro: "However you're connected to the exchange, start here.",
      subnavLabel: "Sections",
      recruitTitle: "New here? Start with the program",
      recruitBody: "Learn what RITE is, see the impact, and find out how to teach abroad, host a teacher, or partner your school or club.",
      recruitCta: "Learn about RITE",
      alumniTitle: "RITE alumni",
      alumniBody: "Find your community by country and role, revisit your profile, and reconnect with fellow teachers, hosts, and leaders.",
      alumniCta: "Go to the community",
      activeTitle: "Current participants",
      activeBody: "Free public resources for teachers, host families, and coordinators right now, enhanced further once you're part of the program.",
      activeCta: "See participant resources"
    },
    about: {
      landingTitle: "More than a trip. More than a seminar.",
      landingIntro: "RITE is a reciprocal educator exchange connecting Wichita, Panama, and Argentina. Here's what RITE is, how the exchange works, its impact, and its history.",
      whyTitle: "Why RITE matters",
      whyBody: "A good teaching idea can reach far beyond one classroom. RITE gives educators the time, tools, and relationships to test new approaches, learn from colleagues in another country, and return home ready to share what works. Living with host families and taking part in school and community life turns professional development into genuine cultural understanding.",
      howTitle: "How the exchange works",
      howIntro: "RITE runs two connected annual programs: an inbound immersion experience in the Wichita area and an outbound educator exchange in Panama.",
      seeFullHistory: "See the full history",
      seeFaq: "See frequently asked questions"
    },
    participate: {
      landingTitle: "Teach. Learn. Connect.",
      landingIntro: "However you'd like to be involved — as a teacher, a host family, a volunteer, or a supporter — start here.",
      teacherTitle: "For teachers",
      teacherBody: "RITE focuses on classroom reality: mixed proficiency, limited time, different learning needs, and resources that vary from school to school. Inbound teachers from Panama and Argentina spend about four weeks in the Wichita area; Wichita-area teachers travel to Panama to share resources and lead a practical seminar. The value reaches far beyond the travelers themselves: outbound teachers lead a full seminar for Panamanian teachers of English, whose own students then benefit too.",
      hostTitle: "Open your home. Expand your world.",
      hostBody: "Host families are at the heart of the inbound RITE experience. A visiting teacher does not only observe schools; they experience Wichita through the people who live here. Hosting creates space for everyday conversation, shared meals, cultural discovery, and friendships that can last for years. Families do not need to plan an elaborate vacation — dinner together, a school event, a grocery trip, a Rotary meeting, or an evening conversation are often the most valuable experiences.",
      hostCta: "Ask about hosting a RITE teacher",
      hostFaqTitle: "Host family questions",
      volunteerTitle: "Volunteer, sponsor, or partner your school",
      volunteerBody: "Rotary members, schools, and community volunteers make RITE possible every year — serving on the committee, arranging school visits, providing transportation, or helping assemble teaching resources.",
      seeSchools: "See schools and clubs",
      storiesTitle: "What participating looks like",
      storiesIntro: "Real people, drawn from the exchange — evidence of what participating in RITE actually looks like.",
      seeAllStories: "Read all stories",
      registerCta: "Express interest as a teacher or host"
    },
    community: {
      landingTitle: "The RITE community",
      landingIntro: "Teachers from Panama and Argentina arrive each year as a cohort — a team that learns, grows, and builds relationships together with host families, Wichita teachers, and program leaders, alongside three decades of alumni, host families, and Rotary leaders.",
      cohortTitle: "A cohort, not just individuals",
      cohortBody: "The 2026 inbound teachers didn't just complete four individual placements — they experienced Wichita together, as a team, alongside the host families, Wichita teachers, and program leaders who welcomed them.",
      directoryCta: "Browse the alumni directory",
      resourcesCta: "See curriculum and toolkit resources",
      currentTitle: "For current participants",
      currentBody: "Free public resources for teachers, host families, and coordinators right now, enhanced further once you're part of the program.",
      storyCta: "Share your story",
      memoriesTitle: "Shared by the community",
      memoriesEmpty: "No memories have been shared yet. Be the first.",
      memoryPhotoAlt: "Photo shared with this memory"
    },
    sections: {
      historyTitle: "Three decades of teacher-to-teacher connection",
      historyIntro:
        "RITE began in 1996 through the vision of Ralph and Armida Hight and a partnership between the Rotary Club of West Wichita and the Rotary Club of West Sedgwick County-Sunrise. What began as a local Rotary initiative became a durable network linking educators and families across the United States, Panama, and Argentina.",
      storiesTitle: "Story archive",
      storiesIntro: "Sourced, permission-vetted stories from teachers, host families, and Rotary leaders.",
      directoryTitle: "Alumni network",
      directoryIntro: "A privacy-safe preview of the member directory and where-are-they-now experience.",
      schoolsTitle: "Schools and clubs",
      schoolsIntro: "Partner schools and Rotary clubs document cooperation, hosting history, and institutional continuity.",
      resourcesTitle: "Curriculum and replication resources",
      resourcesIntro:
        "The seminar's practical English-teaching toolkit, host-family orientation, and replication guide — free and public.",
      faqTitle: "Frequently asked questions",
      faqIntro:
        "Answers drawn from official Rotary sources and the RITE program's own research. Items still awaiting committee confirmation say so plainly.",
      impactTitle: "One teacher can reach hundreds of students",
      impactIntro:
        "The exchange-teacher counts below are only the direct travelers. Outbound teachers each lead a full seminar for Panamanian teachers of English — so the value of RITE multiplies well past the people who got on a plane, reaching the seminar attendees and, through them, their own students.",
      registerTitle: "Create your account",
      registerIntro:
        "Your account, and any claim status, memories, or photos you add after signing in, are created and saved on the RITE server.",
      loginTitle: "Sign in",
      loginIntro: "Enter the email and password you used to register.",
      accountTitle: "Your account",
      accountIntro: "Your profile, claim status, and memories below are all saved on the RITE server.",
      dashboardSummaryTitle: "At a glance",
      claimTitle: "Claim your alumni status",
      claimIntro:
        "Declare your country and the roles you held in different years. This claim is saved on the server and stays pending review — it never changes the public directory.",
      memoriesComposerTitle: "Share a memory",
      coordinatorTitle: "Manage accounts",
      coordinatorIntro: "Coordinators can see every registered account and deactivate one if needed.",
      reviewQueueTitle: "Review submissions",
      reviewQueueIntro:
        "Approve or reject pending claims and memories. Only approved items are ever shown outside this account."
    },
    filters: {
      all: "All",
      panama: "Panama",
      argentina: "Argentina",
      usa: "United States"
    },
    roles: {
      teacher: "Teacher",
      host: "Host family",
      leader: "Rotary leader",
      coordinator: "Coordinator",
      school: "School administrator"
    },
    schoolTypes: {
      school: "Partner school",
      club: "Rotary club"
    },
    labels: {
      partnerSince: "Partner since",
      teachersHosted: "Teachers hosted",
      countryFilter: "Country",
      functionFilter: "Community role",
      participationYears: "Participation years",
      viewProfile: "View profile",
      backToDirectory: "Back to alumni",
      backToSchools: "Back to schools and clubs",
      memories: "Memories",
      pictures: "Pictures",
      suggestions: "Suggestions",
      noMemories: "No reviewed memories have been added yet.",
      noPictures: "No reviewed pictures have been added yet.",
      noSuggestions: "No suggestions have been added yet.",
      noResults: "No profiles match these filters yet.",
      loading: "Loading...",
      loadError: "This content could not be loaded. Confirm the API is running and reachable.",
      notFound: "Not found.",
      role: "I am...",
      fullName: "Full name",
      email: "Email",
      password: "Password",
      country: "Country",
      city: "City",
      languages: "Languages",
      years: "RITE exchange year(s)",
      bio: "Short biography",
      registerButton: "Create account",
      signIn: "Sign in",
      signOut: "Sign out",
      myAccount: "My account",
      register: "Register",
      invalidCredentials: "Invalid email or password.",
      tooManyAttempts: "Too many attempts. Wait five minutes, then try again.",
      invalidEmail: "Enter a valid email address.",
      weakPassword: "Password must be at least 8 characters.",
      duplicateAccount: "This email already has an account. Sign in instead.",
      registerError: "Something went wrong creating your account. Try again.",
      previewLoginNotice: "Keep your password private — this account is real and persists on the server.",
      saveDetails: "Save details",
      detailsSaved: "Details saved.",
      profileSaveError: "Something went wrong saving your details. Try again.",
      dashboardClaimStatusLabel: "Claim status",
      dashboardClaimStatusNone: "Not claimed",
      dashboardMemoriesLabel: "Memories shared",
      dashboardCompletenessLabel: "Profile completeness",
      pendingReviewBadge: "Pending review",
      approvedBadge: "Approved",
      rejectedBadge: "Rejected",
      rejectionReasonLabel: "Reviewer's note",
      claimCountryLabel: "Country",
      claimRoleLabel: "Role",
      claimYearFromLabel: "Year",
      claimYearToLabel: "Through year (optional)",
      claimAddRow: "Add another role/year",
      claimRemoveRow: "Remove",
      claimRangeError:
        "Enter a role and a year between 1996 and now; the through-year can't be before the start year.",
      claimMatchTitle: "Is one of these you?",
      claimMatchNone: "None of these — self-declare instead",
      claimSelfDeclareNameLabel: "Your name for this claim",
      claimSaveButton: "Save claim",
      claimEditButton: "Edit claim",
      claimWithdrawButton: "Withdraw claim",
      claimNoneYet: "You haven't claimed alumni status yet.",
      claimSavedNotice: "Claim saved. It stays pending review and never changes the public directory.",
      claimWithdrawnNotice: "Claim withdrawn.",
      claimSaveError: "Something went wrong saving your claim. Try again.",
      memoryTitleLabel: "Memory title",
      memoryTextLabel: "Your story",
      memoryPhotosLabel: "Photos (optional)",
      memorySaveButton: "Save memory",
      memoryEditButton: "Edit",
      memoryDeleteButton: "Delete",
      memoryNoneYet: "You haven't shared any memories yet.",
      memoryPhotoCapReached: "Each memory can hold up to 3 photos.",
      memoryCapReached: "Each account can hold up to 10 memories.",
      memoryNonImageFile: "Only image files can be attached as photos.",
      memorySaveError: "Something went wrong saving your memory. Try again.",
      cancelButton: "Cancel",
      coordinatorNavLink: "Manage accounts",
      userEmailColumn: "Email",
      userRoleColumn: "Role",
      userStatusColumn: "Status",
      userActionsColumn: "Actions",
      statusActive: "Active",
      statusDeactivated: "Deactivated",
      coordinatorBadge: "Coordinator",
      deactivateButton: "Deactivate",
      reactivateButton: "Reactivate",
      deactivateConfirm: "Deactivate this account? They won't be able to sign in until reactivated.",
      usersLoadError: "Could not load the account list. Confirm you're signed in as a coordinator.",
      forbiddenNotice: "Only coordinators can see this page.",
      reviewClaimsHeading: "Pending claims",
      reviewMemoriesHeading: "Pending memories",
      reviewQueueEmpty: "Nothing is waiting for review.",
      reviewSubmitterLabel: "Submitted by",
      reviewPhotoAlt: "Submitted photo",
      approveButton: "Approve",
      rejectButton: "Reject",
      rejectReasonPrompt: "Reason for rejecting (shown to the member):",
      rejectReasonRequired: "A reason is required to reject.",
      reviewLoadError: "Could not load the review queue. Confirm you're signed in as a coordinator."
    },
    placeholders: {
      name: "e.g. Maria Camarena",
      email: "name@example.org",
      password: "At least 8 characters",
      city: "e.g. Wichita",
      languages: "Spanish, English",
      years: "2019",
      bio: "A few sentences about your RITE experience"
    },
    footerTitle: "Rotary Intercountry Teacher Exchange",
    footerSub: "A program of Rotary District 5680, Wichita, Kansas, with partners in Panama and Argentina"
  },
  es: {
    siteSub: "Intercambio Internacional de Docentes",
    motto: "Dar de Si antes de Pensar en Si",
    heroTitle: "Ensenar. Aprender. Conectar.",
    heroBody:
      "RITE reune a docentes, escuelas, clubes rotarios y familias anfitrionas de Kansas, Panama y Argentina para intercambiar estrategias practicas de ensenanza y construir relaciones duraderas.",
    heroPrimary: "Vea como funciona",
    heroSecondary: "Leer historias",
    areasAlt: "RITE: Ensenar. Aprender. Conectar. — conectando educadores en Wichita, Panama y Argentina",
    nav: {
      about: "Sobre RITE",
      participate: "Participar",
      community: "Comunidad",
      home: "Inicio",
      history: "Historia",
      stories: "Historias",
      directory: "Exalumnos",
      schools: "Escuelas y clubes",
      resources: "Recursos",
      faq: "Preguntas frecuentes",
      impact: "Impacto"
    },
    audience: {
      cardsTitle: "Encuentre su camino en RITE",
      cardsIntro: "Sin importar como esta conectado con el intercambio, comience aqui.",
      subnavLabel: "Secciones",
      recruitTitle: "Nuevo aqui? Comience con el programa",
      recruitBody: "Conozca que es RITE, vea su impacto y descubra como ensenar en el extranjero, hospedar a un docente o asociar su escuela o club.",
      recruitCta: "Conocer RITE",
      alumniTitle: "Exalumnos de RITE",
      alumniBody: "Encuentre su comunidad por pais y por rol, revise su perfil y reconectese con otros docentes, anfitriones y lideres.",
      alumniCta: "Ir a la comunidad",
      activeTitle: "Participantes actuales",
      activeBody: "Recursos publicos gratuitos para docentes, familias anfitrionas y coordinadores ahora mismo, ampliados una vez que forme parte del programa.",
      activeCta: "Ver recursos para participantes"
    },
    about: {
      landingTitle: "Mas que un viaje. Mas que un seminario.",
      landingIntro: "RITE es un intercambio educativo reciproco que conecta Wichita, Panama y Argentina. Aqui esta que es RITE, como funciona el intercambio, su impacto y su historia.",
      whyTitle: "Por que RITE importa",
      whyBody: "Una buena idea de ensenanza puede llegar mucho mas alla de un aula. RITE brinda a los educadores el tiempo, las herramientas y las relaciones para probar nuevos enfoques, aprender de colegas en otro pais y regresar listos para compartir lo que funciona. Vivir con familias anfitrionas y participar en la vida escolar y comunitaria convierte el desarrollo profesional en verdadera comprension cultural.",
      howTitle: "Como funciona el intercambio",
      howIntro: "RITE opera dos programas anuales conectados: una experiencia de inmersion de recepcion en el area de Wichita y un intercambio educativo de envio en Panama.",
      seeFullHistory: "Ver la historia completa",
      seeFaq: "Ver preguntas frecuentes"
    },
    participate: {
      landingTitle: "Ensenar. Aprender. Conectar.",
      landingIntro: "Sin importar como le gustaria participar — como docente, familia anfitriona, voluntario o patrocinador — comience aqui.",
      teacherTitle: "Para docentes",
      teacherBody: "RITE se centra en la realidad del aula: niveles mixtos, tiempo limitado, necesidades de aprendizaje distintas y recursos que varian de escuela a escuela. Los docentes de recepcion de Panama y Argentina pasan unas cuatro semanas en el area de Wichita; los docentes del area de Wichita viajan a Panama para compartir recursos y dirigir un seminario practico. El valor llega mucho mas alla de quienes viajan: los docentes de envio dirigen un seminario completo para docentes panamenos de ingles, cuyos propios estudiantes tambien se benefician.",
      hostTitle: "Abra su hogar. Amplie su mundo.",
      hostBody: "Las familias anfitrionas son el corazon de la experiencia de recepcion de RITE. Un docente visitante no solo observa escuelas; vive Wichita a traves de las personas que viven aqui. Hospedar crea espacio para la conversacion cotidiana, comidas compartidas, descubrimiento cultural y amistades que pueden durar anos. Las familias no necesitan planear unas vacaciones elaboradas — una cena juntos, un evento escolar, una compra, una reunion rotaria o una conversacion nocturna suelen ser las experiencias mas valiosas.",
      hostCta: "Preguntar sobre hospedar a un docente de RITE",
      hostFaqTitle: "Preguntas para familias anfitrionas",
      volunteerTitle: "Sea voluntario, patrocine o asocie su escuela",
      volunteerBody: "Los miembros de Rotary, las escuelas y los voluntarios de la comunidad hacen posible RITE cada ano — sirviendo en el comite, coordinando visitas escolares, brindando transporte o ayudando a preparar recursos de ensenanza.",
      seeSchools: "Ver escuelas y clubes",
      storiesTitle: "Como se ve participar",
      storiesIntro: "Personas reales del intercambio: evidencia de como se ve realmente participar en RITE.",
      seeAllStories: "Leer todas las historias",
      registerCta: "Expresar interes como docente o anfitrion"
    },
    community: {
      landingTitle: "La comunidad RITE",
      landingIntro: "Los docentes de Panama y Argentina llegan cada ano como una cohorte — un equipo que aprende, crece y construye relaciones junto a familias anfitrionas, docentes de Wichita y lideres del programa, junto a tres decadas de exalumnos, familias anfitrionas y lideres rotarios.",
      cohortTitle: "Una cohorte, no solo individuos",
      cohortBody: "Los docentes de recepcion de 2026 no solo completaron cuatro colocaciones individuales: vivieron Wichita juntos, como equipo, junto a las familias anfitrionas, docentes de Wichita y lideres del programa que los recibieron.",
      directoryCta: "Explorar el directorio de exalumnos",
      resourcesCta: "Ver recursos de curriculo y herramientas",
      currentTitle: "Para participantes actuales",
      currentBody: "Recursos publicos gratuitos para docentes, familias anfitrionas y coordinadores ahora mismo, ampliados una vez que forme parte del programa.",
      storyCta: "Compartir su historia",
      memoriesTitle: "Compartido por la comunidad",
      memoriesEmpty: "Todavia no se han compartido memorias. Sea la primera persona.",
      memoryPhotoAlt: "Foto compartida con esta memoria"
    },
    sections: {
      historyTitle: "Tres decadas de conexion entre docentes",
      historyIntro:
        "RITE comenzo en 1996 gracias a la vision de Ralph y Armida Hight y una alianza entre el Club Rotario de West Wichita y el Club Rotario de West Sedgwick County-Sunrise. Lo que empezo como una iniciativa rotaria local se convirtio en una red duradera que conecta educadores y familias en Estados Unidos, Panama y Argentina.",
      storiesTitle: "Archivo de historias",
      storiesIntro: "Historias basadas en fuentes y con permisos verificados de docentes, familias anfitrionas y lideres rotarios.",
      directoryTitle: "Red de exalumnos",
      directoryIntro: "Vista previa segura del directorio de miembros y la seccion donde estan ahora.",
      schoolsTitle: "Escuelas y clubes",
      schoolsIntro: "Escuelas asociadas y clubes rotarios documentan cooperacion, hospedaje y continuidad institucional.",
      resourcesTitle: "Curriculo y recursos de replicacion",
      resourcesIntro:
        "El repertorio practico de ensenanza de ingles del seminario, la orientacion para familias anfitrionas y la guia de replicacion — gratis y publicos.",
      faqTitle: "Preguntas frecuentes",
      faqIntro:
        "Respuestas basadas en fuentes oficiales de Rotary y en la propia investigacion del programa RITE. Los temas que aun esperan confirmacion del comite lo indican claramente.",
      impactTitle: "Un docente puede llegar a cientos de estudiantes",
      impactIntro:
        "Las cifras de docentes de intercambio a continuacion son solo quienes viajaron directamente. Cada docente de envio dirige un seminario completo para docentes panamenos de ingles — el valor de RITE se multiplica mucho mas alla de quienes subieron a un avion, llegando a los asistentes del seminario y, a traves de ellos, a sus propios estudiantes.",
      registerTitle: "Cree su cuenta",
      registerIntro:
        "Su cuenta, y cualquier estado de reclamo, memoria o foto que agregue despues de iniciar sesion, se crean y guardan en el servidor de RITE.",
      loginTitle: "Iniciar sesion",
      loginIntro: "Ingrese el correo y la contrasena con los que se registro.",
      accountTitle: "Su cuenta",
      accountIntro: "Su perfil, estado de reclamo y memorias de abajo se guardan todos en el servidor de RITE.",
      dashboardSummaryTitle: "De un vistazo",
      claimTitle: "Reclame su estatus de exalumno",
      claimIntro:
        "Declare su pais y los roles que tuvo en distintos anos. Este reclamo se guarda en el servidor y queda pendiente de revision; nunca cambia el directorio publico.",
      memoriesComposerTitle: "Comparta una memoria",
      coordinatorTitle: "Administrar cuentas",
      coordinatorIntro: "Los coordinadores pueden ver cada cuenta registrada y desactivarla si es necesario.",
      reviewQueueTitle: "Revisar envios",
      reviewQueueIntro:
        "Apruebe o rechace los reclamos y memorias pendientes. Solo los elementos aprobados se muestran fuera de esta cuenta."
    },
    filters: {
      all: "Todos",
      panama: "Panama",
      argentina: "Argentina",
      usa: "Estados Unidos"
    },
    roles: {
      teacher: "Docente",
      host: "Familia anfitriona",
      leader: "Lider rotario",
      coordinator: "Coordinador",
      school: "Administrador escolar"
    },
    schoolTypes: {
      school: "Escuela asociada",
      club: "Club rotario"
    },
    labels: {
      partnerSince: "Socio desde",
      teachersHosted: "Docentes recibidos",
      countryFilter: "Pais",
      functionFilter: "Rol comunitario",
      participationYears: "Anos de participacion",
      viewProfile: "Ver perfil",
      backToDirectory: "Volver a exalumnos",
      backToSchools: "Volver a escuelas y clubes",
      memories: "Memorias",
      pictures: "Fotos",
      suggestions: "Sugerencias",
      noMemories: "Todavia no hay memorias revisadas.",
      noPictures: "Todavia no hay fotos revisadas.",
      noSuggestions: "Todavia no hay sugerencias.",
      noResults: "Ningun perfil coincide con estos filtros todavia.",
      loading: "Cargando...",
      loadError: "No se pudo cargar este contenido. Confirme que la API este activa y accesible.",
      notFound: "No encontrado.",
      role: "Soy...",
      fullName: "Nombre completo",
      email: "Correo electronico",
      password: "Contrasena",
      country: "Pais",
      city: "Ciudad",
      languages: "Idiomas",
      years: "Ano(s) de intercambio RITE",
      bio: "Biografia breve",
      registerButton: "Crear cuenta",
      signIn: "Iniciar sesion",
      signOut: "Cerrar sesion",
      myAccount: "Mi cuenta",
      register: "Registrarse",
      invalidCredentials: "Correo electronico o contrasena invalidos.",
      tooManyAttempts: "Demasiados intentos. Espere cinco minutos e intente de nuevo.",
      invalidEmail: "Ingrese un correo electronico valido.",
      weakPassword: "La contrasena debe tener al menos 8 caracteres.",
      duplicateAccount: "Este correo ya tiene una cuenta. Inicie sesion en su lugar.",
      registerError: "Ocurrio un error al crear su cuenta. Intente de nuevo.",
      previewLoginNotice: "Mantenga su contrasena privada: esta cuenta es real y permanece en el servidor.",
      saveDetails: "Guardar datos",
      detailsSaved: "Datos guardados.",
      profileSaveError: "Ocurrio un error al guardar sus datos. Intente de nuevo.",
      dashboardClaimStatusLabel: "Estado del reclamo",
      dashboardClaimStatusNone: "Sin reclamo",
      dashboardMemoriesLabel: "Memorias compartidas",
      dashboardCompletenessLabel: "Perfil completo",
      pendingReviewBadge: "Pendiente de revision",
      approvedBadge: "Aprobado",
      rejectedBadge: "Rechazado",
      rejectionReasonLabel: "Nota del revisor",
      claimCountryLabel: "Pais",
      claimRoleLabel: "Rol",
      claimYearFromLabel: "Ano",
      claimYearToLabel: "Hasta el ano (opcional)",
      claimAddRow: "Agregar otro rol/ano",
      claimRemoveRow: "Quitar",
      claimRangeError:
        "Ingrese un rol y un ano entre 1996 y ahora; el ano final no puede ser anterior al ano inicial.",
      claimMatchTitle: "Es usted alguno de estos?",
      claimMatchNone: "Ninguno de estos: declararme por mi cuenta",
      claimSelfDeclareNameLabel: "Su nombre para este reclamo",
      claimSaveButton: "Guardar reclamo",
      claimEditButton: "Editar reclamo",
      claimWithdrawButton: "Retirar reclamo",
      claimNoneYet: "Todavia no ha reclamado estatus de exalumno.",
      claimSavedNotice: "Reclamo guardado. Queda pendiente de revision y nunca cambia el directorio publico.",
      claimWithdrawnNotice: "Reclamo retirado.",
      claimSaveError: "Ocurrio un error al guardar su reclamo. Intente de nuevo.",
      memoryTitleLabel: "Titulo de la memoria",
      memoryTextLabel: "Su historia",
      memoryPhotosLabel: "Fotos (opcional)",
      memorySaveButton: "Guardar memoria",
      memoryEditButton: "Editar",
      memoryDeleteButton: "Eliminar",
      memoryNoneYet: "Todavia no ha compartido memorias.",
      memoryPhotoCapReached: "Cada memoria puede tener hasta 3 fotos.",
      memoryCapReached: "Cada cuenta puede tener hasta 10 memorias.",
      memoryNonImageFile: "Solo se pueden adjuntar archivos de imagen como fotos.",
      memorySaveError: "Ocurrio un error al guardar su memoria. Intente de nuevo.",
      cancelButton: "Cancelar",
      coordinatorNavLink: "Administrar cuentas",
      userEmailColumn: "Correo electronico",
      userRoleColumn: "Rol",
      userStatusColumn: "Estado",
      userActionsColumn: "Acciones",
      statusActive: "Activa",
      statusDeactivated: "Desactivada",
      coordinatorBadge: "Coordinador",
      deactivateButton: "Desactivar",
      reactivateButton: "Reactivar",
      deactivateConfirm: "Desactivar esta cuenta? No podra iniciar sesion hasta que se reactive.",
      usersLoadError: "No se pudo cargar la lista de cuentas. Confirme que inicio sesion como coordinador.",
      forbiddenNotice: "Solo los coordinadores pueden ver esta pagina.",
      reviewClaimsHeading: "Reclamos pendientes",
      reviewMemoriesHeading: "Memorias pendientes",
      reviewQueueEmpty: "No hay nada pendiente de revision.",
      reviewSubmitterLabel: "Enviado por",
      reviewPhotoAlt: "Foto enviada",
      approveButton: "Aprobar",
      rejectButton: "Rechazar",
      rejectReasonPrompt: "Motivo del rechazo (se muestra al miembro):",
      rejectReasonRequired: "Se requiere un motivo para rechazar.",
      reviewLoadError: "No se pudo cargar la cola de revision. Confirme que inicio sesion como coordinador."
    },
    placeholders: {
      name: "p. ej. Maria Camarena",
      email: "nombre@example.org",
      password: "Al menos 8 caracteres",
      city: "p. ej. Wichita",
      languages: "espanol, ingles",
      years: "2019",
      bio: "Unas pocas oraciones sobre su experiencia con RITE"
    },
    footerTitle: "Intercambio Internacional de Docentes de Rotary",
    footerSub: "Un programa del Distrito 5680 de Rotary, Wichita, Kansas, con socios en Panama y Argentina"
  }
};

function readPath(lang, path) {
  return path.split(".").reduce((value, key) => value?.[key], copy[lang]);
}

export function localize(value, lang) {
  return value && typeof value === "object" ? value[lang] ?? value.en : value;
}

const LanguageContext = createContext(null);

export function LanguageProvider({ children }) {
  const [lang, setLang] = useState(() => {
    try {
      return window.localStorage.getItem("rite-lang") === "es" ? "es" : "en";
    } catch {
      return "en";
    }
  });

  const value = useMemo(
    () => ({
      lang,
      setLang: (next) => {
        setLang(next);
        try {
          window.localStorage.setItem("rite-lang", next);
        } catch {
          // Private-browsing modes may block storage; language just won't persist.
        }
      },
      t: (path) => readPath(lang, path),
      localize: (localizedValue) => localize(localizedValue, lang)
    }),
    [lang]
  );

  return <LanguageContext.Provider value={value}>{children}</LanguageContext.Provider>;
}

export function useLanguage() {
  const context = useContext(LanguageContext);
  if (!context) {
    throw new Error("useLanguage must be used within a LanguageProvider");
  }
  return context;
}
