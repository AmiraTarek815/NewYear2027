using System;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Tao.OpenGl;

namespace NewYear2027
{
    class Shader
    {
        int ProgramID;

        public Shader(string vertex_shader_file_path, string fragment_shader_file_path)
        {
            ProgramID = LoadShaders(vertex_shader_file_path, fragment_shader_file_path);
        }

        // Compiles and links the vertex and fragment shaders into a GPU program
        int LoadShaders(string vs_path, string fs_path)
        {
            int vertexShaderID = Gl.glCreateShader(Gl.GL_VERTEX_SHADER);
            int fragmentShaderID = Gl.glCreateShader(Gl.GL_FRAGMENT_SHADER);
            string vertexShaderCode = "";
            string fragmentShaderCode = "";

            try
            {
                using (StreamReader sr = new StreamReader(vs_path))
                    vertexShaderCode = sr.ReadToEnd();
            }
            catch { return 0; }

            Gl.glShaderSource(vertexShaderID, 1, new[] { vertexShaderCode }, new[] { vertexShaderCode.Length });
            Gl.glCompileShader(vertexShaderID);

            int[] parameters = new int[1];
            Gl.glGetShaderiv((uint)vertexShaderID, Gl.GL_INFO_LOG_LENGTH, parameters);
            if (parameters[0] > 0)
            {
                StringBuilder il = new StringBuilder(parameters[0]);
                Gl.glGetShaderInfoLog(vertexShaderID, parameters[0], IntPtr.Zero, il);
                MessageBox.Show("Error in vertex shader: \r\n" + il);
            }

            try
            {
                using (StreamReader sr = new StreamReader(fs_path))
                    fragmentShaderCode = sr.ReadToEnd();
            }
            catch { return 0; }

            Gl.glShaderSource(fragmentShaderID, 1, new[] { fragmentShaderCode }, new[] { fragmentShaderCode.Length });
            Gl.glCompileShader(fragmentShaderID);

            Gl.glGetShaderiv((uint)fragmentShaderID, Gl.GL_INFO_LOG_LENGTH, parameters);
            if (parameters[0] > 0)
            {
                StringBuilder il = new StringBuilder(parameters[0]);
                Gl.glGetShaderInfoLog(fragmentShaderID, parameters[0], IntPtr.Zero, il);
                MessageBox.Show("Error in fragment shader: \r\n" + il);
            }

            int ProgramID = Gl.glCreateProgram();
            Gl.glAttachShader(ProgramID, vertexShaderID);
            Gl.glAttachShader(ProgramID, fragmentShaderID);
            Gl.glLinkProgram(ProgramID);

            Gl.glDeleteShader(vertexShaderID);
            Gl.glDeleteShader(fragmentShaderID);
            return ProgramID;
        }

        public void UseShader() => Gl.glUseProgram(ProgramID);

        public void SetMatrix(string name, float[] matrix)
        {
            int loc = Gl.glGetUniformLocation(ProgramID, name);
            if (loc != -1)
                Gl.glUniformMatrix4fv(loc, 1, Gl.GL_FALSE, matrix);
        }

        public void SetVector4(string name, float x, float y, float z, float w)
        {
            int loc = Gl.glGetUniformLocation(ProgramID, name);
            if (loc != -1)
                Gl.glUniform4f(loc, x, y, z, w);
        }

        public void DestroyShader() => Gl.glDeleteProgram(ProgramID);
    }
}