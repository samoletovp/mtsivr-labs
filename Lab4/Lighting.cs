using System.Numerics;

namespace Lab4;

internal sealed class Lighting
{
    private readonly Vector3 light, view, half, color;
    private readonly Material material;
    private readonly float intensity, viewHalf;
    private readonly string model;

    internal Lighting(Settings settings, Vector3 view)
    {
        light = Vector3.Normalize(Settings.Vector(settings.Light.Direction));
        this.view = view;
        var sum = light + view;
        half = sum.LengthSquared() > 1e-10f ? Vector3.Normalize(sum) : Vector3.Zero;
        viewHalf = Math.Clamp(Vector3.Dot(view, half), 0, 1);
        color = Settings.Vector(settings.Material.Color);
        material = settings.Material;
        intensity = settings.Light.Intensity;
        model = settings.ReflectionModel;
    }

    internal Vector3 Shade(Vector3 normal)
    {
        float nl = Math.Clamp(Vector3.Dot(normal, light), 0, 1);
        float nv = Math.Clamp(Vector3.Dot(normal, view), 0, 1);
        var result = color * (material.Ambient + intensity * material.Diffuse * nl);
        if (model == "lambert" || nl <= 0 || nv <= 0 || viewHalf <= 1e-6f)
            return result;

        float nh = Math.Clamp(Vector3.Dot(normal, half), 0, 1);
        float specular = model == "blinn-phong"
            ? MathF.Pow(nh, material.Shininess)
            : CookTorrance(nl, nv, nh);
        return result + new Vector3(intensity * material.Specular * specular);
    }

    private float CookTorrance(float nl, float nv, float nh)
    {
        // Beckmann D, Torrance–Sparrow G and Schlick's approximation for F.
        if (nh < 0.001f || nv < 0.000001f) return 0;
        float m2 = material.Roughness * material.Roughness;
        float c2 = nh * nh;
        float d = MathF.Exp((c2 - 1) / (m2 * c2)) / (MathF.PI * m2 * c2 * c2);
        float g = MathF.Min(1, 2 * nh * MathF.Min(nv, nl) / viewHalf);
        float f = material.F0 + (1 - material.F0) * MathF.Pow(1 - viewHalf, 5);
        // BRDF = D*F*G / (4*nl*nv); multiply by nl and cancel it.
        return d * f * g / (4 * nv);
    }
}
