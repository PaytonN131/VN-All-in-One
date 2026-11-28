using System;
using System.Globalization;
using System.Xml;

static class ImageStyles {
    public const int Custom=6;
    public static readonly string[] Names={"Natural","Noche suave","Luminoso","Colores vivos","Cálido","Blanco y negro","Personalizado","Frío suave","Lectura descansada","Sombras claras","Cine tenue","Sin ajustes"};
    // Same six inexpensive controls used by the live filter and recordings.
    public static readonly double[][] Values={
        new[]{.7,0,1,1,0,1},new[]{.5,-.12,.95,.85,.035,1},new[]{.6,.07,1.02,1.02,0,1.08},
        new[]{.8,0,1.1,1.25,0,1},new[]{.6,0,1.02,1,.06,1},new[]{.7,0,1.08,0,0,1},null,
        new[]{.6,0,1.02,.95,-.035,1},new[]{.35,-.025,.94,.82,.025,1.03},
        new[]{.5,.025,.96,.95,0,1.18},new[]{.55,-.035,1.08,.88,.015,.95},new[]{0.0,0,1,1,0,1}
    };
    public static double[] ReadPersonal(XmlElement node) {
        var values=new double[6];
        for(int i=0;i<values.Length;i++) {
            if(!Double.TryParse(node.GetAttribute("estiloPersonal"+i),NumberStyles.Float,CultureInfo.InvariantCulture,out values[i])||Double.IsNaN(values[i])||Double.IsInfinity(values[i]))return null;
        }
        double[] min={0,-.35,.6,0,-.2,.65},max={2,.35,1.5,1.8,.2,1.5};
        for(int i=0;i<6;i++)values[i]=Math.Max(min[i],Math.Min(max[i],values[i]));
        return values;
    }
    public static void WritePersonal(XmlWriter writer,double[] values) {
        if(values==null)return;
        for(int i=0;i<6;i++)writer.WriteAttributeString("estiloPersonal"+i,values[i].ToString("R",CultureInfo.InvariantCulture));
    }
}
