using System;
using System.Collections.Generic;
using System.Text;

namespace RealGasSystem;

/// <summary>
/// Real-gas chemistry for Combustor's sandbox. The stoichiometry is the real
/// balanced equation; the autoignition temperatures come from NIST/NFPA/DIPPR
/// data. energyRelease is deliberately expressed in the game's dimensionless
/// units, so it is calibrated to the solver rather than copied as kJ/mol.
/// </summary>
internal static class ReactionCatalog
{
    internal const string Marker = "# --- REAL GAS SYSTEM REACTIONS (managed block, do not edit by hand) ---";
    internal const string CatalogVersion = "1.1.0";

    internal static readonly ReactionDefinition[] All =
    {
        new ReactionDefinition
        {
            Key = "hydrogen-burn",
            Name = "RGS Hydrogen Burn",
            Title = "Hydrogen burn",
            TitleEs = "Combustión de hidrógeno",
            ReactantA = "Hydrogen", CoefA = 2f,
            ReactantB = "Oxygen", CoefB = 1f,
            ProductC = "Water vapour", CoefC = 2f,
            IgnitionK = 858f, InductionTime = 0.25f, ProgressDecay = 3f, Rate = 8f,
            EnergyRelease = 9000f, ColorHex = "#FFB3B3",
            Blurb = "Hydrogen autoignites in oxygen at about 858 K. The stoichiometric mixture gives only water vapour and a large heat release.",
            BlurbEs = "El hidrógeno se autoinflama en oxígeno a unos 858 K. La mezcla estequiométrica produce solo vapor de agua y mucho calor.",
            Source = "NIST Chemistry WebBook; autoignition temperature from NFPA 2 and DIPPR."
        },
        new ReactionDefinition
        {
            Key = "methane-burn",
            Name = "RGS Methane Burn",
            Title = "Methane burn",
            TitleEs = "Combustión de metano",
            ReactantA = "Methane", CoefA = 1f,
            ReactantB = "Oxygen", CoefB = 2f,
            ProductC = "Carbon dioxide", CoefC = 1f,
            ProductD = "Water vapour", CoefD = 2f,
            MinAmountB = 0.10f,
            IgnitionK = 810f, InductionTime = 0.6f, ProgressDecay = 3f, Rate = 6f,
            EnergyRelease = 11000f, ColorHex = "#7FFFD4",
            Blurb = "Natural-gas combustion. Methane needs about 810 K to ignite in oxygen and produces carbon dioxide and water vapour.",
            BlurbEs = "Combustión de gas natural. El metano necesita unos 810 K para arder en oxígeno y produce dióxido de carbono y vapor de agua.",
            Source = "NIST Chemistry WebBook; autoignition temperature from NFPA 54 and DIPPR."
        },
        new ReactionDefinition
        {
            Key = "ethane-burn",
            Name = "RGS Ethane Burn",
            Title = "Ethane burn",
            TitleEs = "Combustión de etano",
            ReactantA = "Ethane", CoefA = 2f,
            ReactantB = "Oxygen", CoefB = 7f,
            ProductC = "Carbon dioxide", CoefC = 4f,
            ProductD = "Water vapour", CoefD = 6f,
            MinAmountB = 0.12f,
            IgnitionK = 745f, InductionTime = 0.7f, ProgressDecay = 3f, Rate = 5f,
            EnergyRelease = 12000f, ColorHex = "#A8D8B8",
            Blurb = "Ethane burns in oxygen above about 745 K. Two moles of ethane consume seven moles of oxygen.",
            BlurbEs = "El etano arde en oxígeno por encima de unos 745 K. Dos moles de etano consumen siete moles de oxígeno.",
            Source = "NIST Chemistry WebBook; autoignition temperature from DIPPR."
        },
        new ReactionDefinition
        {
            Key = "propane-burn",
            Name = "RGS Propane Burn",
            Title = "Propane burn",
            TitleEs = "Combustión de propano",
            ReactantA = "Propane", CoefA = 1f,
            ReactantB = "Oxygen", CoefB = 5f,
            ProductC = "Carbon dioxide", CoefC = 3f,
            ProductD = "Water vapour", CoefD = 4f,
            MinAmountB = 0.12f,
            IgnitionK = 723f, InductionTime = 0.7f, ProgressDecay = 3f, Rate = 5f,
            EnergyRelease = 12500f, ColorHex = "#C8D8E8",
            Blurb = "LPG combustion. Propane autoignites near 723 K and gives three moles of carbon dioxide and four of water per mole burned.",
            BlurbEs = "Combustión de GLP. El propano se autoinflama cerca de 723 K y da tres moles de dióxido de carbono y cuatro de agua por mol quemado.",
            Source = "NIST Chemistry WebBook; autoignition temperature from NFPA 58 and DIPPR."
        },
        new ReactionDefinition
        {
            Key = "butane-burn",
            Name = "RGS Butane Burn",
            Title = "Butane burn",
            TitleEs = "Combustión de butano",
            ReactantA = "n-Butane", CoefA = 2f,
            ReactantB = "Oxygen", CoefB = 13f,
            ProductC = "Carbon dioxide", CoefC = 8f,
            ProductD = "Water vapour", CoefD = 10f,
            MinAmountB = 0.15f,
            IgnitionK = 678f, InductionTime = 0.8f, ProgressDecay = 3f, Rate = 4f,
            EnergyRelease = 13500f, ColorHex = "#D8C8A8",
            Blurb = "Butane has the lowest autoignition temperature of the straight-chain alkanes here, about 678 K.",
            BlurbEs = "El butano tiene la temperatura de autoignición más baja de los alcanos lineales incluidos, unos 678 K.",
            Source = "NIST Chemistry WebBook; autoignition temperature from DIPPR."
        },
        new ReactionDefinition
        {
            Key = "ethylene-burn",
            Name = "RGS Ethylene Burn",
            Title = "Ethylene burn",
            TitleEs = "Combustión de etileno",
            ReactantA = "Ethylene", CoefA = 1f,
            ReactantB = "Oxygen", CoefB = 3f,
            ProductC = "Carbon dioxide", CoefC = 2f,
            ProductD = "Water vapour", CoefD = 2f,
            MinAmountB = 0.10f,
            IgnitionK = 763f, InductionTime = 0.5f, ProgressDecay = 3f, Rate = 6f,
            EnergyRelease = 11500f, ColorHex = "#B8E0C8",
            Blurb = "The simplest alkene burns above about 763 K. It also hydrogenates to ethane over Thorite at 400-600 K.",
            BlurbEs = "El alqueno más simple arde por encima de unos 763 K. También se hidrogena a etano sobre Torita a 400-600 K.",
            Source = "NIST Chemistry WebBook; autoignition temperature from DIPPR."
        },
        new ReactionDefinition
        {
            Key = "acetylene-burn",
            Name = "RGS Acetylene Burn",
            Title = "Acetylene burn",
            TitleEs = "Combustión de acetileno",
            ReactantA = "Acetylene", CoefA = 2f,
            ReactantB = "Oxygen", CoefB = 5f,
            ProductC = "Carbon dioxide", CoefC = 4f,
            ProductD = "Water vapour", CoefD = 2f,
            MinAmountB = 0.10f,
            IgnitionK = 578f, InductionTime = 0.3f, ProgressDecay = 3f, Rate = 7f,
            EnergyRelease = 14000f, ColorHex = "#FFD9A8",
            Blurb = "Acetylene has a very low autoignition temperature, about 578 K, and a hot, fast oxy-acetylene flame.",
            BlurbEs = "El acetileno tiene una temperatura de autoignición muy baja, unos 578 K, y una llama oxiacetilénica rápida y muy caliente.",
            Source = "NIST Chemistry WebBook; autoignition temperature from NFPA 51 and DIPPR."
        },
        new ReactionDefinition
        {
            Key = "co-burn",
            Name = "RGS Carbon Monoxide Burn",
            Title = "Carbon monoxide burn",
            TitleEs = "Combustión de monóxido de carbono",
            ReactantA = "Carbon monoxide", CoefA = 2f,
            ReactantB = "Oxygen", CoefB = 1f,
            ProductC = "Carbon dioxide", CoefC = 2f,
            MinAmountA = 0.06f,
            IgnitionK = 882f, InductionTime = 0.5f, ProgressDecay = 3f, Rate = 5f,
            EnergyRelease = 5500f, ColorHex = "#D9D9D9",
            Blurb = "Carbon monoxide burns with a pale blue flame above about 882 K, closing the carbon cycle to carbon dioxide.",
            BlurbEs = "El monóxido de carbono arde con llama azul pálida por encima de unos 882 K, cerrando el ciclo del carbono hasta dióxido de carbono.",
            Source = "NIST Chemistry WebBook; autoignition temperature from DIPPR."
        },
        new ReactionDefinition
        {
            Key = "ammonia-burn",
            Name = "RGS Ammonia Burn",
            Title = "Ammonia burn",
            TitleEs = "Combustión de amoníaco",
            ReactantA = "Ammonia", CoefA = 4f,
            ReactantB = "Oxygen", CoefB = 3f,
            ProductC = "Nitrogen", CoefC = 2f,
            ProductD = "Water vapour", CoefD = 6f,
            MinAmountA = 0.06f, MinAmountB = 0.10f,
            IgnitionK = 924f, InductionTime = 0.7f, ProgressDecay = 3f, Rate = 4f,
            EnergyRelease = 6000f, ColorHex = "#B8F0A8",
            Blurb = "Ammonia is hard to ignite: about 924 K in oxygen. The clean overall products are nitrogen and water vapour.",
            BlurbEs = "El amoníaco es difícil de encender: unos 924 K en oxígeno. Los productos globales limpios son nitrógeno y vapor de agua.",
            Source = "NIST Chemistry WebBook; autoignition temperature from NFPA 55 and DIPPR."
        },
        new ReactionDefinition
        {
            Key = "h2s-burn",
            Name = "RGS Hydrogen Sulfide Burn",
            Title = "Hydrogen sulfide burn",
            TitleEs = "Combustión de sulfuro de hidrógeno",
            ReactantA = "Hydrogen sulfide", CoefA = 2f,
            ReactantB = "Oxygen", CoefB = 3f,
            ProductC = "Sulfur dioxide", CoefC = 2f,
            ProductD = "Water vapour", CoefD = 2f,
            MinAmountB = 0.10f,
            IgnitionK = 763f, InductionTime = 0.5f, ProgressDecay = 3f, Rate = 5f,
            EnergyRelease = 7500f, ColorHex = "#F0E0A0",
            Blurb = "Hydrogen sulfide burns above about 763 K to sulfur dioxide and water vapour. Both products are hazardous.",
            BlurbEs = "El sulfuro de hidrógeno arde por encima de unos 763 K y produce dióxido de azufre y vapor de agua. Ambos productos son peligrosos.",
            Source = "NIST Chemistry WebBook; autoignition temperature from DIPPR."
        },
        new ReactionDefinition
        {
            Key = "no-oxidation",
            Name = "RGS Nitric Oxide Oxidation",
            Title = "Nitric oxide oxidation",
            TitleEs = "Oxidación de óxido nítrico",
            ReactantA = "Nitric oxide", CoefA = 2f,
            ReactantB = "Oxygen", CoefB = 1f,
            ProductC = "Nitrogen dioxide", CoefC = 2f,
            MinAmountA = 0.05f, MinAmountB = 0.06f,
            IgnitionK = 0f, MaxTemperatureK = 600f,
            InductionTime = 1.0f, ProgressDecay = 2f, Rate = 2f,
            EnergyRelease = 3000f, ColorHex = "#E0A080",
            Blurb = "Nitric oxide combines with oxygen spontaneously at ambient temperature. The step is limited by the NO2/N2O4 equilibrium.",
            BlurbEs = "El óxido nítrico se combina con oxígeno de forma espontánea a temperatura ambiente. El paso está limitado por el equilibrio NO2/N2O4.",
            Source = "NIST Chemistry WebBook; termolecular NO oxidation kinetics (Atkinson et al.)."
        },
        new ReactionDefinition
        {
            Key = "hf-burn",
            Name = "RGS Hydrogen Fluoride Burn",
            Title = "Hydrogen fluoride burn",
            TitleEs = "Combustión de fluoruro de hidrógeno",
            ReactantA = "Hydrogen", CoefA = 1f,
            ReactantB = "Fluorine", CoefB = 1f,
            ProductC = "Hydrogen fluoride", CoefC = 2f,
            MinAmountA = 0.03f, MinAmountB = 0.03f,
            IgnitionK = 0f, InductionTime = 0.05f, ProgressDecay = 4f, Rate = 12f,
            EnergyRelease = 12000f, ColorHex = "#C8FFA8",
            Blurb = "Hydrogen and fluorine react spontaneously and violently, even at cryogenic temperatures. This is the most energetic step in the set.",
            BlurbEs = "El hidrógeno y el flúor reaccionan de forma espontánea y violenta, incluso a temperaturas criogénicas. Es el paso más energético del conjunto.",
            Source = "NIST Chemistry WebBook; H2/F2 chain-ignition data."
        },
        new ReactionDefinition
        {
            Key = "fluorine-water",
            Name = "RGS Fluorine Water Burn",
            Title = "Fluorine water burn",
            TitleEs = "Combustión de flúor con agua",
            ReactantA = "Fluorine", CoefA = 2f,
            ReactantB = "Water vapour", CoefB = 2f,
            ProductC = "Hydrogen fluoride", CoefC = 4f,
            ProductD = "Oxygen", CoefD = 1f,
            MinAmountA = 0.04f, MinAmountB = 0.05f,
            IgnitionK = 0f, InductionTime = 0.2f, ProgressDecay = 3f, Rate = 6f,
            EnergyRelease = 6000f, ColorHex = "#E0FFB0",
            Blurb = "Fluorine oxidises water on contact, producing hydrogen fluoride and releasing oxygen.",
            BlurbEs = "El flúor oxida el agua al contacto, produciendo fluoruro de hidrógeno y liberando oxígeno.",
            Source = "NIST Chemistry WebBook; fluorine/water reaction enthalpy."
        },
        new ReactionDefinition
        {
            Key = "hcl-burn",
            Name = "RGS Hydrogen Chloride Burn",
            Title = "Hydrogen chloride burn",
            TitleEs = "Combustión de cloruro de hidrógeno",
            ReactantA = "Hydrogen", CoefA = 1f,
            ReactantB = "Chlorine", CoefB = 1f,
            ProductC = "Hydrogen chloride", CoefC = 2f,
            MinAmountA = 0.04f, MinAmountB = 0.05f,
            IgnitionK = 600f, InductionTime = 1.2f, ProgressDecay = 2f, Rate = 3f,
            EnergyRelease = 7000f, ColorHex = "#A8F0D8",
            Blurb = "Hydrogen and chlorine combine above about 600 K (or under strong light) to give hydrogen chloride.",
            BlurbEs = "El hidrógeno y el cloro se combinan por encima de unos 600 K (o con luz intensa) para dar cloruro de hidrógeno.",
            Source = "NIST Chemistry WebBook; H2/Cl2 photochemical chain data."
        },
        new ReactionDefinition
        {
            Key = "ammonia-chlorination",
            Name = "RGS Ammonia Chlorination",
            Title = "Ammonia chlorination",
            TitleEs = "Cloración de amoníaco",
            ReactantA = "Ammonia", CoefA = 2f,
            ReactantB = "Chlorine", CoefB = 3f,
            ProductC = "Nitrogen", CoefC = 1f,
            ProductD = "Hydrogen chloride", CoefD = 6f,
            MinAmountA = 0.05f, MinAmountB = 0.08f,
            IgnitionK = 0f, InductionTime = 1.0f, ProgressDecay = 2f, Rate = 3f,
            EnergyRelease = 5000f, ColorHex = "#D8F0B8",
            Blurb = "Chlorine oxidises ammonia at ambient temperature. The overall reaction shown here gives nitrogen and hydrogen chloride; chloramines can form as intermediates.",
            BlurbEs = "El cloro oxida el amoníaco a temperatura ambiente. La reacción global mostrada da nitrógeno y cloruro de hidrógeno; pueden formarse cloraminas como intermedios.",
            Source = "NIST Chemistry WebBook; ammonia/chlorine redox chemistry."
        },
        new ReactionDefinition
        {
            Key = "n2o-decomposition",
            Name = "RGS Nitrous Oxide Decomposition",
            Title = "Nitrous oxide decomposition",
            TitleEs = "Descomposición de óxido nitroso",
            ReactantA = "Nitrous oxide", CoefA = 1f,
            ReactantB = "Nitrous oxide", CoefB = 1f,
            ProductC = "Nitrogen", CoefC = 2f,
            ProductD = "Oxygen", CoefD = 1f,
            MinAmountA = 0.08f, MinAmountB = 0.08f,
            IgnitionK = 850f, InductionTime = 1.5f, ProgressDecay = 2f, Rate = 3f,
            EnergyRelease = 3500f, ColorHex = "#A8D8FF",
            Blurb = "Nitrous oxide decomposes exothermically above about 850 K into nitrogen and oxygen, feeding any fuel present.",
            BlurbEs = "El óxido nitroso se descompone de forma exotérmica por encima de unos 850 K en nitrógeno y oxígeno, alimentando cualquier combustible presente.",
            Source = "NIST Chemistry WebBook; N2O thermal decomposition data."
        },
        new ReactionDefinition
        {
            Key = "no2-dimerisation",
            Name = "RGS Nitrogen Dioxide Dimerisation",
            Title = "Nitrogen dioxide dimerisation",
            TitleEs = "Dimerización de dióxido de nitrógeno",
            ReactantA = "Nitrogen dioxide", CoefA = 1f,
            ReactantB = "Nitrogen dioxide", CoefB = 1f,
            ProductC = "Dinitrogen tetroxide", CoefC = 1f,
            MinAmountA = 0.06f, MinAmountB = 0.06f,
            IgnitionK = 0f, MaxTemperatureK = 315f,
            InductionTime = 2f, ProgressDecay = 1f, Rate = 1.5f,
            EnergyRelease = 2500f, ColorHex = "#D88A5A",
            Blurb = "Below about 315 K, nitrogen dioxide dimerises to dinitrogen tetroxide. The equilibrium shifts back to NO2 when heated.",
            BlurbEs = "Por debajo de unos 315 K, el dióxido de nitrógeno se dimeriza a tetróxido de dinitrógeno. El equilibrio vuelve a NO2 al calentar.",
            Source = "NIST Chemistry WebBook; NO2/N2O4 equilibrium data."
        },
        new ReactionDefinition
        {
            Key = "steam-reforming",
            Name = "RGS Steam Methane Reforming",
            Title = "Steam methane reforming",
            TitleEs = "Reformado de metano con vapor",
            ReactantA = "Methane", CoefA = 1f,
            ReactantB = "Water vapour", CoefB = 1f,
            ProductC = "Carbon monoxide", CoefC = 1f,
            ProductD = "Hydrogen", CoefD = 3f,
            MinAmountA = 0.06f, MinAmountB = 0.08f,
            Catalyst = "Thorite", MinCatalyst = 0.10f,
            IgnitionK = 900f, MaxTemperatureK = 1300f, MinPressure = 500f,
            InductionTime = 2f, ProgressDecay = 1.5f, Rate = 1.5f,
            EnergyRelease = -10000f, ColorHex = "#A8C8FF",
            Blurb = "The industrial route to hydrogen: methane and steam over a hot catalyst give carbon monoxide and hydrogen. Strongly endothermic.",
            BlurbEs = "La ruta industrial al hidrógeno: metano y vapor sobre un catalizador caliente dan monóxido de carbono e hidrógeno. Muy endotérmica.",
            Source = "NIST Chemistry WebBook; industrial steam reforming conditions (700-1100 C)."
        },
        new ReactionDefinition
        {
            Key = "water-gas-shift",
            Name = "RGS Water Gas Shift",
            Title = "Water gas shift",
            TitleEs = "Desplazamiento gas-agua",
            ReactantA = "Carbon monoxide", CoefA = 1f,
            ReactantB = "Water vapour", CoefB = 1f,
            ProductC = "Carbon dioxide", CoefC = 1f,
            ProductD = "Hydrogen", CoefD = 1f,
            MinAmountA = 0.06f, MinAmountB = 0.08f,
            Catalyst = "Thorite", MinCatalyst = 0.05f,
            IgnitionK = 450f, MaxTemperatureK = 800f,
            InductionTime = 1.5f, ProgressDecay = 2f, Rate = 2f,
            EnergyRelease = 4000f, ColorHex = "#B8D8FF",
            Blurb = "Carbon monoxide and steam shift to carbon dioxide and hydrogen over a catalyst. This is the second step of industrial hydrogen production.",
            BlurbEs = "El monóxido de carbono y el vapor se desplazan a dióxido de carbono e hidrógeno sobre un catalizador. Es la segunda etapa de la producción industrial de hidrógeno.",
            Source = "NIST Chemistry WebBook; industrial water-gas shift conditions."
        },
        new ReactionDefinition
        {
            Key = "ammonia-synthesis",
            Name = "RGS Ammonia Synthesis",
            Title = "Ammonia synthesis",
            TitleEs = "Síntesis de amoníaco",
            ReactantA = "Nitrogen", CoefA = 1f,
            ReactantB = "Hydrogen", CoefB = 3f,
            ProductC = "Ammonia", CoefC = 2f,
            MinAmountA = 0.08f, MinAmountB = 0.10f,
            Catalyst = "Thorite", MinCatalyst = 0.10f,
            IgnitionK = 650f, MaxTemperatureK = 800f, MinPressure = 1000f,
            InductionTime = 2f, ProgressDecay = 1.5f, Rate = 1.5f,
            EnergyRelease = 6000f, ColorHex = "#C8F0A0",
            Blurb = "The Haber-Bosch step: nitrogen and hydrogen combine over a catalyst at high pressure. The reaction is exothermic and favoured by compression.",
            BlurbEs = "La etapa Haber-Bosch: el nitrógeno y el hidrógeno se combinan sobre un catalizador a alta presión. La reacción es exotérmica y favorecida por la compresión.",
            Source = "NIST Chemistry WebBook; Haber-Bosch conditions (450-600 C, 150-300 bar)."
        },
        new ReactionDefinition
        {
            Key = "co2-methanation",
            Name = "RGS Carbon Dioxide Methanation",
            Title = "Carbon dioxide methanation",
            TitleEs = "Metanización de dióxido de carbono",
            ReactantA = "Carbon dioxide", CoefA = 1f,
            ReactantB = "Hydrogen", CoefB = 4f,
            ProductC = "Methane", CoefC = 1f,
            ProductD = "Water vapour", CoefD = 2f,
            MinAmountA = 0.06f, MinAmountB = 0.12f,
            Catalyst = "Thorite", MinCatalyst = 0.10f,
            IgnitionK = 600f, MaxTemperatureK = 800f, MinPressure = 500f,
            InductionTime = 2f, ProgressDecay = 1.5f, Rate = 1.5f,
            EnergyRelease = 8000f, ColorHex = "#A8E8C8",
            Blurb = "The Sabatier reaction: carbon dioxide and hydrogen make methane and water over a catalyst. It is the reverse of steam reforming and closes the carbon loop.",
            BlurbEs = "La reacción Sabatier: el dióxido de carbono y el hidrógeno producen metano y agua sobre un catalizador. Es la inversa del reformado con vapor y cierra el ciclo del carbono.",
            Source = "NIST Chemistry WebBook; Sabatier reaction data."
        },
        new ReactionDefinition
        {
            Key = "ethylene-hydrogenation",
            Name = "RGS Ethylene Hydrogenation",
            Title = "Ethylene hydrogenation",
            TitleEs = "Hidrogenación de etileno",
            ReactantA = "Ethylene", CoefA = 1f,
            ReactantB = "Hydrogen", CoefB = 1f,
            ProductC = "Ethane", CoefC = 1f,
            MinAmountA = 0.06f, MinAmountB = 0.05f,
            Catalyst = "Thorite", MinCatalyst = 0.10f,
            IgnitionK = 400f, MaxTemperatureK = 600f,
            InductionTime = 1f, ProgressDecay = 2f, Rate = 2f,
            EnergyRelease = 4000f, ColorHex = "#B8E8C8",
            Blurb = "Ethylene adds hydrogen over a catalyst to form ethane. This is a mild, exothermic hydrogenation, not a combustion step.",
            BlurbEs = "El etileno adiciona hidrógeno sobre un catalizador para formar etano. Es una hidrogenación suave y exotérmica, no una combustión.",
            Source = "NIST Chemistry WebBook; catalytic hydrogenation data."
        },
        new ReactionDefinition
        {
            Key = "acetylene-hydrogenation",
            Name = "RGS Acetylene Hydrogenation",
            Title = "Acetylene hydrogenation",
            TitleEs = "Hidrogenación de acetileno",
            ReactantA = "Acetylene", CoefA = 1f,
            ReactantB = "Hydrogen", CoefB = 2f,
            ProductC = "Ethane", CoefC = 1f,
            MinAmountA = 0.06f, MinAmountB = 0.08f,
            Catalyst = "Thorite", MinCatalyst = 0.10f,
            IgnitionK = 400f, MaxTemperatureK = 600f,
            InductionTime = 1f, ProgressDecay = 2f, Rate = 2f,
            EnergyRelease = 6000f, ColorHex = "#D8E8B8",
            Blurb = "Acetylene is fully hydrogenated to ethane over a catalyst. Selective hydrogenation is used industrially to remove acetylene from ethylene streams.",
            BlurbEs = "El acetileno se hidrogena completamente a etano sobre un catalizador. La hidrogenación selectiva se usa industrialmente para eliminar acetileno de corrientes de etileno.",
            Source = "NIST Chemistry WebBook; selective acetylene hydrogenation data."
        },
        new ReactionDefinition
        {
            Key = "scr",
            Name = "RGS Nitric Oxide Reduction",
            Title = "Nitric oxide reduction by ammonia",
            TitleEs = "Reducción de óxido nítrico con amoníaco",
            ReactantA = "Ammonia", CoefA = 4f,
            ReactantB = "Nitric oxide", CoefB = 6f,
            ProductC = "Nitrogen", CoefC = 5f,
            ProductD = "Water vapour", CoefD = 6f,
            MinAmountA = 0.06f, MinAmountB = 0.08f,
            Catalyst = "Thorite", MinCatalyst = 0.05f,
            IgnitionK = 550f, MaxTemperatureK = 900f,
            InductionTime = 1.5f, ProgressDecay = 2f, Rate = 2f,
            EnergyRelease = 7000f, ColorHex = "#C8E8A8",
            Blurb = "Selective catalytic reduction: ammonia reduces nitric oxide to nitrogen and water over a catalyst. It is the standard NOx-control step.",
            BlurbEs = "Reducción catalítica selectiva: el amoníaco reduce el óxido nítrico a nitrógeno y agua sobre un catalizador. Es la etapa estándar de control de NOx.",
            Source = "NIST Chemistry WebBook; SCR stoichiometry and catalyst window."
        },
        new ReactionDefinition
        {
            Key = "co-no-reduction",
            Name = "RGS Carbon Monoxide Reduction",
            Title = "Carbon monoxide reduction by nitric oxide",
            TitleEs = "Reducción de monóxido de carbono con óxido nítrico",
            ReactantA = "Carbon monoxide", CoefA = 2f,
            ReactantB = "Nitric oxide", CoefB = 2f,
            ProductC = "Carbon dioxide", CoefC = 2f,
            ProductD = "Nitrogen", CoefD = 1f,
            MinAmountA = 0.06f, MinAmountB = 0.06f,
            Catalyst = "Thorite", MinCatalyst = 0.05f,
            IgnitionK = 500f, MaxTemperatureK = 900f,
            InductionTime = 1.5f, ProgressDecay = 2f, Rate = 2f,
            EnergyRelease = 6000f, ColorHex = "#D8D8C8",
            Blurb = "Carbon monoxide reduces nitric oxide over a catalyst to carbon dioxide and nitrogen, another three-way catalyst pathway.",
            BlurbEs = "El monóxido de carbono reduce el óxido nítrico sobre un catalizador a dióxido de carbono y nitrógeno, otra ruta de catalizador de tres vías.",
            Source = "NIST Chemistry WebBook; three-way catalyst stoichiometry."
        },
        new ReactionDefinition
        {
            Key = "h2-n2o",
            Name = "RGS Hydrogen Nitrous Oxide",
            Title = "Hydrogen reduction by nitrous oxide",
            TitleEs = "Reducción de hidrógeno con óxido nitroso",
            ReactantA = "Hydrogen", CoefA = 1f,
            ReactantB = "Nitrous oxide", CoefB = 1f,
            ProductC = "Nitrogen", CoefC = 1f,
            ProductD = "Water vapour", CoefD = 1f,
            MinAmountA = 0.05f, MinAmountB = 0.06f,
            IgnitionK = 700f, InductionTime = 0.8f, ProgressDecay = 2f, Rate = 4f,
            EnergyRelease = 7000f, ColorHex = "#B8E8E8",
            Blurb = "Nitrous oxide is an oxidiser: it oxidises hydrogen to water vapour and releases nitrogen above about 700 K.",
            BlurbEs = "El óxido nitroso es un comburente: oxida el hidrógeno a vapor de agua y libera nitrógeno por encima de unos 700 K.",
            Source = "NIST Chemistry WebBook; N2O/H2 combustion data."
        },
        new ReactionDefinition
        {
            Key = "co-n2o",
            Name = "RGS Carbon Monoxide Nitrous Oxide",
            Title = "Carbon monoxide reduction by nitrous oxide",
            TitleEs = "Reducción de monóxido de carbono con óxido nitroso",
            ReactantA = "Carbon monoxide", CoefA = 1f,
            ReactantB = "Nitrous oxide", CoefB = 1f,
            ProductC = "Carbon dioxide", CoefC = 1f,
            ProductD = "Nitrogen", CoefD = 1f,
            MinAmountA = 0.06f, MinAmountB = 0.06f,
            IgnitionK = 600f, InductionTime = 0.8f, ProgressDecay = 2f, Rate = 4f,
            EnergyRelease = 6000f, ColorHex = "#D8D8D8",
            Blurb = "Carbon monoxide is oxidised to carbon dioxide by nitrous oxide above about 600 K, releasing nitrogen.",
            BlurbEs = "El monóxido de carbono se oxida a dióxido de carbono con óxido nitroso por encima de unos 600 K, liberando nitrógeno.",
            Source = "NIST Chemistry WebBook; N2O/CO combustion data."
        },
        new ReactionDefinition
        {
            Key = "reverse-wgs",
            Name = "RGS Reverse Water Gas Shift",
            Title = "Reverse water gas shift",
            TitleEs = "Desplazamiento inverso gas-agua",
            ReactantA = "Carbon dioxide", CoefA = 1f,
            ReactantB = "Hydrogen", CoefB = 1f,
            ProductC = "Carbon monoxide", CoefC = 1f,
            ProductD = "Water vapour", CoefD = 1f,
            MinAmountA = 0.06f, MinAmountB = 0.08f,
            Catalyst = "Thorite", MinCatalyst = 0.05f,
            IgnitionK = 900f,
            InductionTime = 2f, ProgressDecay = 1.5f, Rate = 1f,
            EnergyRelease = -4000f, ColorHex = "#D8C8FF",
            Blurb = "At high temperature, carbon dioxide and hydrogen run the water gas shift backwards, producing carbon monoxide and water. Endothermic.",
            BlurbEs = "A alta temperatura, el dióxido de carbono y el hidrógeno invierten el desplazamiento gas-agua, produciendo monóxido de carbono y agua. Endotérmica.",
            Source = "NIST Chemistry WebBook; reverse water-gas shift thermodynamics."
        }
    };

    internal static int Count => All.Length;

    internal static List<string> ValidateStoichiometry()
    {
        List<string> errors = new List<string>();
        for (int i = 0; i < All.Length; i++)
        {
            if (!All[i].IsBalanced(out string imbalance))
            {
                errors.Add(All[i].Name + ": " + imbalance);
            }
        }
        return errors;
    }

    internal static string BuildCsvBlock()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine(Marker);
        sb.AppendLine("# catalog-version: " + CatalogVersion);
        sb.AppendLine("# Real-gas chemistry appended by the Real Gas System mod. Built-in steps are untouched.");
        sb.AppendLine("# Stoichiometry and ignition temperatures: NIST Chemistry WebBook, NFPA and DIPPR.");
        sb.AppendLine("# Catalytic windows are representative industrial ranges, not fitted kinetics.");
        sb.AppendLine("# energyRelease is game-scaled, not a literal kJ/mol value.");
        for (int i = 0; i < All.Length; i++)
        {
            sb.AppendLine(All[i].CsvLine);
        }
        return sb.ToString();
    }

    internal static ReactionDefinition Find(string keyOrName)
    {
        if (string.IsNullOrEmpty(keyOrName))
        {
            return null;
        }
        for (int i = 0; i < All.Length; i++)
        {
            if (string.Equals(All[i].Key, keyOrName, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(All[i].Name, keyOrName, StringComparison.OrdinalIgnoreCase))
            {
                return All[i];
            }
        }
        return null;
    }

    internal static List<ReactionDefinition> ForSpecies(string species)
    {
        List<ReactionDefinition> list = new List<ReactionDefinition>();
        if (string.IsNullOrEmpty(species))
        {
            return list;
        }
        for (int i = 0; i < All.Length; i++)
        {
            if (All[i].Involves(species))
            {
                list.Add(All[i]);
            }
        }
        return list;
    }

    internal static List<ReactionDefinition> ForMixture(IReadOnlyList<GasFraction> composition)
    {
        List<ReactionDefinition> list = new List<ReactionDefinition>();
        if (composition == null || composition.Count == 0)
        {
            return list;
        }
        for (int i = 0; i < All.Length; i++)
        {
            ReactionDefinition reaction = All[i];
            bool hasA = false;
            bool hasB = false;
            for (int j = 0; j < composition.Count; j++)
            {
                GasFraction fraction = composition[j];
                if (fraction == null || fraction.Fraction <= 0.0001)
                {
                    continue;
                }
                string name = fraction.Substance != null ? fraction.Substance.Name : fraction.Label;
                if (string.Equals(name, reaction.ReactantA, StringComparison.OrdinalIgnoreCase))
                {
                    hasA = true;
                }
                if (string.Equals(name, reaction.ReactantB, StringComparison.OrdinalIgnoreCase))
                {
                    hasB = true;
                }
            }
            if (hasA && hasB)
            {
                list.Add(reaction);
            }
        }
        return list;
    }
}
