using UnityEngine;
using UnityEditor;
using System.Globalization;
using System.IO;
using System.Text;
 
public class ObjExporter 
{
    public static string MeshToString(MeshFilter mf) 
    {
        Mesh m = mf.sharedMesh;
        // tolerate a missing Renderer or fewer materials than submeshes
        Renderer rend = mf.GetComponent<Renderer>();
        Material[] mats = rend != null ? rend.sharedMaterials : new Material[0];
        
        StringBuilder sb = new StringBuilder();
        
        sb.Append("g ").Append(mf.name).Append("\n");
        foreach(Vector3 v in m.vertices) 
        {
            sb.Append(string.Format(CultureInfo.InvariantCulture, "v {0} {1} {2}\n",v.x,v.y,v.z));
        }
        sb.Append("\n");
        foreach(Vector3 v in m.normals) 
        {
            sb.Append(string.Format(CultureInfo.InvariantCulture, "vn {0} {1} {2}\n",v.x,v.y,v.z));
        }
        sb.Append("\n");
        foreach(Vector3 v in m.uv)
        {
            sb.Append(string.Format(CultureInfo.InvariantCulture, "vt {0} {1}\n",v.x,v.y));
        }
        for (int material=0; material < m.subMeshCount; material ++)
        {
            sb.Append("\n");
            // safe material name lookup
            string matName = (material < mats.Length && mats[material] != null) ? mats[material].name : "default";
            sb.Append("usemtl ").Append(matName).Append("\n");
            sb.Append("usemap ").Append(matName).Append("\n");
                
            int[] triangles = m.GetTriangles(material);
            for (int i=0;i<triangles.Length;i+=3)
            {
                sb.Append(string.Format(CultureInfo.InvariantCulture, "f {0}/{0}/{0} {1}/{1}/{1} {2}/{2}/{2}\n", 
                    triangles[i]+1, triangles[i+1]+1, triangles[i+2]+1));
            }
        }
        return sb.ToString();
    }

	[MenuItem ("CUSTOM/Export to Obj")]
    public static void MeshToFile()
    {
		// validate selection before exporting
		Transform selected = Selection.activeTransform;
		MeshFilter filter = selected != null ? selected.GetComponent<MeshFilter>() : null;
		if (filter == null || filter.sharedMesh == null)
		{
		    Debug.LogWarning("ObjExporter: select a GameObject with a MeshFilter and a mesh.");
		    return;
		}

		string path = EditorUtility.SaveFilePanel("obj export", "", "", "obj");
	  	if (path.Length != 0)
		{
			using (StreamWriter sw = new StreamWriter(path)) 
	        {
				sw.Write(MeshToString(filter));
			}			
		}    	
    }
}